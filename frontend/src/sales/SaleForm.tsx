import { useEffect, useRef, useState } from "react";
import {
  Alert,
  Button,
  Group,
  NumberInput,
  Stack,
  Table,
  Text,
  TextInput,
} from "@mantine/core";
import { getErrorMessage } from "../api/errors.ts";
import { getProducts, type ProductWithStockResponse } from "../api/products.ts";
import { formatDate, oneYearBefore, today } from "../lib/dates.ts";
import { formatQuantity, stockAfterOutbound } from "../lib/inventory.ts";
import { formatMoney } from "../lib/money.ts";
import { lineAmount, saleTotal } from "../lib/sales.ts";
import { findProductByCode } from "../lib/search.ts";
import ProductPicker from "../components/ProductPicker.tsx";

type SaleLine = {
  product: ProductWithStockResponse;
  // "" when the field is empty, as NumberInput reports it
  quantity: number | string;
};

function validQuantity(quantity: number | string): number | null {
  return Number(quantity) >= 1 ? Number(quantity) : null;
}

function SaleForm() {
  const [products, setProducts] = useState<ProductWithStockResponse[] | null>(
    null,
  );
  const [productText, setProductText] = useState("");
  const [lines, setLines] = useState<SaleLine[]>([]);
  const [saleDate, setSaleDate] = useState(() => today());
  // A quantity is marked as wrong only once the user leaves it: it is empty for a moment while being replaced
  const [editingQuantityOf, setEditingQuantityOf] = useState<number | null>(
    null,
  );
  const [generalError, setGeneralError] = useState<string | null>(null);

  const productInputRef = useRef<HTMLInputElement>(null);

  const total = saleTotal(
    lines.flatMap((line) => {
      const quantity = validQuantity(line.quantity);
      return quantity === null
        ? []
        : [{ salePrice: line.product.salePrice, quantity }];
    }),
  );

  useEffect(() => {
    const controller = new AbortController();

    async function loadProducts() {
      try {
        setProducts(await getProducts(controller.signal));
      } catch (error) {
        if (!controller.signal.aborted) {
          setGeneralError(getErrorMessage(error));
        }
      }
    }

    loadProducts();
    return () => controller.abort();
  }, []);

  function addProduct(product: ProductWithStockResponse) {
    setLines((current) => {
      const index = current.findIndex((line) => line.product.id === product.id);
      if (index === -1) {
        return [...current, { product, quantity: 1 }];
      }
      return current.with(index, {
        ...current[index],
        quantity: Number(current[index].quantity) + 1,
      });
    });
    setProductText("");
  }

  function changeQuantity(productId: number, quantity: number | string) {
    setLines((current) =>
      current.map((line) =>
        line.product.id === productId ? { ...line, quantity } : line,
      ),
    );
  }

  function removeLine(productId: number) {
    setLines((current) =>
      current.filter((line) => line.product.id !== productId),
    );
    productInputRef.current?.focus();
  }

  return (
    <Stack>
      {generalError && <Alert color="red">{generalError}</Alert>}
      <ProductPicker
        products={products}
        text={productText}
        product={null}
        onChange={(text, picked) => {
          const product = picked ?? findProductByCode(products, text);
          if (product) {
            addProduct(product);
          } else {
            setProductText(text);
          }
        }}
        onPick={() => productInputRef.current?.focus()}
        inputRef={productInputRef}
      />
      {lines.length === 0 ? (
        <Text c="dimmed">
          Escanee o busque un producto para agregarlo a la venta.
        </Text>
      ) : (
        // Fixed widths keep the columns from shifting as quantities and subtotals change; the product takes the rest
        <Table layout="fixed">
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Producto</Table.Th>
              <Table.Th w={120}>Cantidad</Table.Th>
              <Table.Th w={130} ta="right">
                Precio unitario
              </Table.Th>
              <Table.Th w={110} ta="right">
                Subtotal
              </Table.Th>
              <Table.Th w={150} pl="lg">
                Stock
              </Table.Th>
              <Table.Th w={90} />
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {lines.map((line) => {
              const quantity = validQuantity(line.quantity);
              const stockAfter =
                quantity === null
                  ? null
                  : stockAfterOutbound(line.product.stock, quantity);
              return (
                <Table.Tr key={line.product.id}>
                  <Table.Td>
                    <Text size="sm" style={{ overflowWrap: "anywhere" }}>
                      {line.product.name}
                    </Text>
                    <Text size="xs" c="dimmed">
                      {line.product.code}
                    </Text>
                  </Table.Td>
                  <Table.Td>
                    <NumberInput
                      aria-label={`Cantidad de ${line.product.name}`}
                      w={100}
                      allowDecimal={false}
                      allowNegative={false}
                      // Beyond 9 digits the value no longer fits the API's integer
                      isAllowed={({ value }) => value.length <= 9}
                      hideControls
                      value={line.quantity}
                      onChange={(value) =>
                        changeQuantity(line.product.id, value)
                      }
                      onFocus={() => setEditingQuantityOf(line.product.id)}
                      onBlur={() => setEditingQuantityOf(null)}
                      error={
                        quantity === null &&
                        editingQuantityOf !== line.product.id
                      }
                    />
                  </Table.Td>
                  <Table.Td ta="right">
                    {formatMoney(line.product.salePrice)}
                  </Table.Td>
                  <Table.Td ta="right">
                    {quantity === null
                      ? "—"
                      : formatMoney(
                          lineAmount(line.product.salePrice, quantity),
                        )}
                  </Table.Td>
                  <Table.Td pl="lg">
                    {stockAfter === null ? (
                      "—"
                    ) : (
                      <Text size="sm" c={stockAfter < 0 ? "red" : undefined}>
                        {formatQuantity(line.product.stock)} →{" "}
                        {formatQuantity(stockAfter)}
                      </Text>
                    )}
                  </Table.Td>
                  <Table.Td>
                    <Button
                      variant="subtle"
                      color="red"
                      size="xs"
                      onClick={() => removeLine(line.product.id)}
                    >
                      Quitar
                    </Button>
                  </Table.Td>
                </Table.Tr>
              );
            })}
          </Table.Tbody>
        </Table>
      )}
      <Group justify="space-between" align="flex-end">
        <TextInput
          type="date"
          label="Fecha"
          min={oneYearBefore(today())}
          max={today()}
          value={saleDate}
          onChange={(event) => setSaleDate(event.currentTarget.value)}
        />
        <Text size="xl" fw={700}>
          Total: {formatMoney(total)}
        </Text>
      </Group>
      {saleDate !== "" && saleDate !== today() && (
        <Text fw={700}>
          Fecha de la venta: {formatDate(saleDate)} (no es hoy)
        </Text>
      )}
    </Stack>
  );
}

export default SaleForm;
