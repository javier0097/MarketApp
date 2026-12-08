import { useEffect, useRef, useState } from "react";
import { Alert, Stack, Text } from "@mantine/core";
import { getErrorMessage } from "../api/errors.ts";
import { getProducts, type ProductWithStockResponse } from "../api/products.ts";
import { findProductByCode } from "../lib/search.ts";
import ProductPicker from "../components/ProductPicker.tsx";

type SaleLine = {
  product: ProductWithStockResponse;
  quantity: number;
};

function SaleForm() {
  const [products, setProducts] = useState<ProductWithStockResponse[] | null>(
    null,
  );
  const [productText, setProductText] = useState("");
  const [lines, setLines] = useState<SaleLine[]>([]);
  const [generalError, setGeneralError] = useState<string | null>(null);

  const productInputRef = useRef<HTMLInputElement>(null);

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
        quantity: current[index].quantity + 1,
      });
    });
    setProductText("");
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
        <Stack gap="xs">
          {lines.map((line) => (
            <Text key={line.product.id}>
              {line.product.name} · {line.product.code} — {line.quantity}
            </Text>
          ))}
        </Stack>
      )}
    </Stack>
  );
}

export default SaleForm;
