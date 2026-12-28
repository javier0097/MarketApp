import { useEffect, useRef, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Checkbox,
  Group,
  NumberInput,
  Stack,
  Table,
  Text,
  TextInput,
} from "@mantine/core";
import {
  getErrorMessage,
  unexpectedErrorMessage,
  ValidationError,
} from "../api/errors.ts";
import { getProducts, type ProductWithStockResponse } from "../api/products.ts";
import { createSale, type SaleResponse } from "../api/sales.ts";
import { formatDate, oneYearBefore, today } from "../lib/dates.ts";
import { formatQuantity, stockAfterOutbound } from "../lib/inventory.ts";
import { formatMoney, toThousandths } from "../lib/money.ts";
import { lineAmount, saleTotal } from "../lib/sales.ts";
import { findProductByCode } from "../lib/search.ts";
import ConfirmModal from "../components/ConfirmModal.tsx";
import ProductPicker from "../components/ProductPicker.tsx";
import SaleSavedAlert from "./SaleSavedAlert.tsx";

type SaleLine = {
  product: ProductWithStockResponse;
  // "" when the field is empty, as NumberInput reports it
  quantity: number | string;
};

type FieldErrors = Record<string, string[]>;

const noteMaxLength = 500;

const totalErrorFields = ["total", "paidAmount"];

function lineErrorFields(index: number) {
  return [`lines[${index}].productId`, `lines[${index}].quantity`];
}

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
  const [qrPayment, setQrPayment] = useState(false);
  const [paid, setPaid] = useState<number | string>("");
  const [note, setNote] = useState("");
  // A quantity is marked as wrong only once the user leaves it: it is empty for a moment while being replaced
  const [editingQuantityOf, setEditingQuantityOf] = useState<number | null>(
    null,
  );
  const [confirmingClear, setConfirmingClear] = useState(false);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [generalError, setGeneralError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [lastSaved, setLastSaved] = useState<SaleResponse | null>(null);

  const dateInputRef = useRef<HTMLInputElement>(null);
  const productInputRef = useRef<HTMLInputElement>(null);
  const quantityInputRefs = useRef(new Map<number, HTMLInputElement>());
  const paidInputRef = useRef<HTMLInputElement>(null);
  const noteInputRef = useRef<HTMLInputElement>(null);

  const total = saleTotal(
    lines.flatMap((line) => {
      const quantity = validQuantity(line.quantity);
      return quantity === null
        ? []
        : [{ salePrice: line.product.salePrice, quantity }];
    }),
  );
  const units = lines.reduce(
    (sum, line) => sum + (validQuantity(line.quantity) ?? 0),
    0,
  );
  // Positive is the change to give back, negative what is still missing
  const paymentDifference =
    paid === "" || total === 0 ? null : toThousandths(Number(paid)) - total;
  const paymentMissing = paymentDifference !== null && paymentDifference < 0;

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

  function clearErrors(isCleared: (field: string) => boolean) {
    setErrors((current) =>
      Object.fromEntries(
        Object.entries(current).filter(([field]) => !isCleared(field)),
      ),
    );
  }

  function clearLineErrors() {
    clearErrors(
      (field) => field.startsWith("lines") || totalErrorFields.includes(field),
    );
  }

  function addProduct(product: ProductWithStockResponse) {
    setLastSaved(null);
    clearLineErrors();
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
    const index = lines.findIndex((line) => line.product.id === productId);
    clearErrors(
      (field) =>
        lineErrorFields(index).includes(field) ||
        totalErrorFields.includes(field),
    );
    setLines((current) =>
      current.map((line) =>
        line.product.id === productId ? { ...line, quantity } : line,
      ),
    );
  }

  function removeLine(productId: number) {
    // With no products the payment and the note are hidden, so they would reach the next sale unnoticed
    if (lines.length === 1) {
      clearSale();
      return;
    }

    clearLineErrors();
    setLines((current) =>
      current.filter((line) => line.product.id !== productId),
    );
    productInputRef.current?.focus();
  }

  function clearSale() {
    // Focus first: leaving a field makes Mantine's NumberInput emit its old value again,
    // which would undo the clearing below if it came after it
    productInputRef.current?.focus();
    setLines([]);
    setQrPayment(false);
    setPaid("");
    setNote("");
    setErrors({});
  }

  function confirmClear() {
    setConfirmingClear(false);
    clearSale();
  }

  function cancelClear() {
    setConfirmingClear(false);
    productInputRef.current?.focus();
  }

  function showFieldErrors(fieldErrors: FieldErrors) {
    setErrors(fieldErrors);

    const shownFields = [
      "saleDate",
      "total",
      "paidAmount",
      "note",
      ...lines.flatMap((_, index) => lineErrorFields(index)),
    ];
    const notShown = Object.entries(fieldErrors)
      .filter(([field]) => !shownFields.includes(field))
      .flatMap(([, messages]) => messages);
    if (notShown.length > 0 || Object.keys(fieldErrors).length === 0) {
      setGeneralError(
        notShown.length > 0 ? notShown.join(" ") : unexpectedErrorMessage,
      );
    }

    // In screen order, so focus goes to the first field with an error
    const firstLineWithError = lines.find((_, index) =>
      lineErrorFields(index).some((field) => fieldErrors[field]),
    );
    if (fieldErrors.saleDate) {
      dateInputRef.current?.focus();
    } else if (firstLineWithError) {
      quantityInputRefs.current.get(firstLineWithError.product.id)?.focus();
    } else if (fieldErrors.paidAmount) {
      paidInputRef.current?.focus();
    } else if (fieldErrors.note) {
      noteInputRef.current?.focus();
    }
  }

  async function saveSale() {
    if (saving) {
      return;
    }

    setGeneralError(null);
    setLastSaved(null);
    setSaving(true);
    try {
      const sale = await createSale({
        saleDate: saleDate === "" ? null : saleDate,
        paymentMethod: qrPayment ? "Qr" : "Cash",
        paidAmount: paid === "" ? null : toThousandths(Number(paid)),
        note,
        lines: lines.map((line) => ({
          productId: line.product.id,
          quantity: line.quantity === "" ? null : Number(line.quantity),
        })),
      });
      setLastSaved(sale);
      clearSale();
    } catch (error) {
      if (error instanceof ValidationError) {
        showFieldErrors(error.errors);
      } else {
        setGeneralError(getErrorMessage(error));
      }
      return;
    } finally {
      setSaving(false);
    }

    // The stock shown for the next sale must include the one just saved
    try {
      setProducts(await getProducts());
    } catch (error) {
      setGeneralError(getErrorMessage(error));
    }
  }

  return (
    <Stack>
      {generalError && <Alert color="red">{generalError}</Alert>}
      {lastSaved && <SaleSavedAlert sale={lastSaved} />}
      <Stack gap="xs" align="flex-start">
        <TextInput
          ref={dateInputRef}
          type="date"
          label="Fecha"
          min={oneYearBefore(today())}
          max={today()}
          value={saleDate}
          onChange={(event) => {
            setSaleDate(event.currentTarget.value);
            clearErrors((field) => field === "saleDate");
          }}
          error={errors.saleDate?.[0]}
        />
        {saleDate !== "" && saleDate !== today() && (
          <Text fw={700}>
            Fecha de la venta: {formatDate(saleDate)} (no es hoy)
          </Text>
        )}
      </Stack>
      <Group align="flex-end" wrap="nowrap">
        <Box flex={1}>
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
            showSalePrice
          />
        </Box>
        {lines.length > 0 && (
          <Button
            variant="subtle"
            color="red"
            onClick={() => setConfirmingClear(true)}
          >
            Vaciar venta
          </Button>
        )}
      </Group>
      <ConfirmModal
        opened={confirmingClear}
        title="¿Vaciar la venta?"
        confirmLabel="Vaciar venta"
        onConfirm={confirmClear}
        onCancel={cancelClear}
      >
        {lines.length === 1
          ? "Se quitará 1 producto"
          : `Se quitarán ${lines.length} productos`}
        {units > lines.length && ` (${formatQuantity(units)} unidades)`}.
        También se borrarán el pago y la nota.
      </ConfirmModal>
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
              <Table.Th w={80}>Cantidad</Table.Th>
              <Table.Th w={130} ta="right">
                Precio unitario
              </Table.Th>
              <Table.Th w={110} ta="right">
                Subtotal
              </Table.Th>
              <Table.Th w={120} pl="lg">
                Stock
              </Table.Th>
              <Table.Th w={72} />
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {lines.map((line, index) => {
              const quantity = validQuantity(line.quantity);
              const [productField, quantityField] = lineErrorFields(index);
              const lineErrors = [
                ...(errors[productField] ?? []),
                ...(errors[quantityField] ?? []),
              ];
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
                    {lineErrors.map((message) => (
                      <Text key={message} size="sm" c="red">
                        {message}
                      </Text>
                    ))}
                  </Table.Td>
                  <Table.Td>
                    <NumberInput
                      ref={(input) => {
                        if (input) {
                          quantityInputRefs.current.set(line.product.id, input);
                        } else {
                          quantityInputRefs.current.delete(line.product.id);
                        }
                      }}
                      aria-label={`Cantidad de ${line.product.name}`}
                      w={60}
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
                        errors[quantityField] !== undefined ||
                        (quantity === null &&
                          editingQuantityOf !== line.product.id)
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
      {lines.length > 0 && (
        <Stack align="flex-start" gap="sm">
          <div>
            <Text size="xl" fw={700}>
              Total: {formatMoney(total)}
            </Text>
            {errors.total && (
              <Text size="sm" c="red">
                {errors.total[0]}
              </Text>
            )}
          </div>
          <Group align="flex-start">
            <NumberInput
              ref={paidInputRef}
              label="Pagó con"
              w={200}
              leftSection="Bs"
              decimalSeparator=","
              decimalScale={2}
              allowNegative={false}
              // More digits than the API accepts: a barcode scanned here must exceed the limit, not be cut down to a valid amount
              isAllowed={({ value }) => value.split(".")[0].length <= 6}
              hideControls
              disabled={qrPayment}
              value={paid}
              onChange={(value) => {
                setPaid(value);
                clearErrors((field) => field === "paidAmount");
              }}
              onBlur={() =>
                setPaid((current) =>
                  current === "" ? current : Number(current).toFixed(2),
                )
              }
              error={
                errors.paidAmount && (paymentMissing || errors.paidAmount[0])
              }
            />
            <Checkbox
              mt={34}
              label="Pago por QR"
              checked={qrPayment}
              onChange={(event) => {
                setQrPayment(event.currentTarget.checked);
                setPaid("");
                clearErrors((field) => field === "paidAmount");
              }}
            />
          </Group>
          {paymentDifference !== null &&
            (paymentMissing || !errors.paidAmount) && (
              <Text size="lg" fw={700} c={paymentMissing ? "red" : undefined}>
                {paymentMissing
                  ? `Faltan ${formatMoney(-paymentDifference)}`
                  : `Cambio: ${formatMoney(paymentDifference)}`}
              </Text>
            )}
          <TextInput
            ref={noteInputRef}
            label="Nota"
            w="100%"
            value={note}
            onChange={(event) => {
              setNote(event.currentTarget.value);
              clearErrors((field) => field === "note");
            }}
            description={`${note.length}/${noteMaxLength}`}
            inputWrapperOrder={["label", "input", "description", "error"]}
            error={errors.note?.[0]}
          />
          <Button onClick={saveSale} loading={saving}>
            Guardar venta
          </Button>
        </Stack>
      )}
    </Stack>
  );
}

export default SaleForm;
