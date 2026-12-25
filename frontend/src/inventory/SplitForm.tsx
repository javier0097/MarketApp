import { useEffect, useRef, useState, type SubmitEvent } from "react";
import { Alert, Button, NumberInput, Stack, Text } from "@mantine/core";
import {
  getErrorMessage,
  unexpectedErrorMessage,
  ValidationError,
} from "../api/errors.ts";
import {
  createSplit,
  getStockSummary,
  type SplitResponse,
  type StockSummaryResponse,
} from "../api/inventoryMovements.ts";
import { getProducts, type ProductWithStockResponse } from "../api/products.ts";
import { formatShortDate } from "../lib/dates.ts";
import {
  formatQuantity,
  packagesCost,
  stockAfterInbound,
  stockAfterOutbound,
} from "../lib/inventory.ts";
import { formatMoney } from "../lib/money.ts";
import { findProductByCode, notChosenMessage } from "../lib/search.ts";
import ProductPicker from "../components/ProductPicker.tsx";
import SplitSavedAlert from "./SplitSavedAlert.tsx";

type FieldErrors = Record<string, string[]>;

function SplitForm() {
  const [products, setProducts] = useState<ProductWithStockResponse[] | null>(
    null,
  );
  const [packageText, setPackageText] = useState("");
  const [pickedPackage, setPickedPackage] =
    useState<ProductWithStockResponse | null>(null);
  const [packageQuantity, setPackageQuantity] = useState<number | string>(1);
  const [unitText, setUnitText] = useState("");
  const [pickedUnit, setPickedUnit] = useState<ProductWithStockResponse | null>(
    null,
  );
  const [unitsPerPackage, setUnitsPerPackage] = useState<number | string>("");
  const [saving, setSaving] = useState(false);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [generalError, setGeneralError] = useState<string | null>(null);
  const [loadedSummary, setLoadedSummary] = useState<{
    productId: number;
    summary: StockSummaryResponse;
  } | null>(null);
  const [lastSaved, setLastSaved] = useState<SplitResponse | null>(null);

  const packageInputRef = useRef<HTMLInputElement>(null);
  const packageQuantityInputRef = useRef<HTMLInputElement>(null);
  const unitInputRef = useRef<HTMLInputElement>(null);
  const unitsPerPackageInputRef = useRef<HTMLInputElement>(null);

  // Derived on every render, so a code scanned before the products finished loading is recognized when they arrive
  const packageProduct =
    pickedPackage ?? findProductByCode(products, packageText);
  const unitProduct = pickedUnit ?? findProductByCode(products, unitText);

  const packageProductId = packageProduct?.id;
  // A summary that arrives for another package is never shown
  const packageSummary =
    loadedSummary !== null && loadedSummary.productId === packageProductId
      ? loadedSummary.summary
      : null;

  const packagesOut =
    Number(packageQuantity) >= 1 ? Number(packageQuantity) : null;
  const unitsIn =
    packagesOut !== null && Number(unitsPerPackage) >= 1
      ? packagesOut * Number(unitsPerPackage)
      : null;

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

  useEffect(() => {
    if (packageProductId === undefined) {
      return;
    }

    const controller = new AbortController();

    async function loadSummary(id: number) {
      try {
        const summary = await getStockSummary(id, controller.signal);
        setLoadedSummary({ productId: id, summary });
      } catch (error) {
        if (!controller.signal.aborted) {
          setGeneralError(getErrorMessage(error));
        }
      }
    }

    loadSummary(packageProductId);
    return () => controller.abort();
  }, [packageProductId]);

  function clearFieldErrors(...fields: string[]) {
    setErrors((current) =>
      Object.fromEntries(
        Object.entries(current).filter(([field]) => !fields.includes(field)),
      ),
    );
  }

  function showFieldErrors(fieldErrors: FieldErrors) {
    setErrors(fieldErrors);

    // In screen order, so focus goes to the first field with an error
    const fieldInputs = [
      ["packageProductId", packageInputRef],
      ["packageQuantity", packageQuantityInputRef],
      ["unitProductId", unitInputRef],
      ["unitsPerPackage", unitsPerPackageInputRef],
    ] as const;
    const firstWithError = fieldInputs.find(([field]) => fieldErrors[field]);
    if (firstWithError) {
      firstWithError[1].current?.focus();
    } else {
      setGeneralError(unexpectedErrorMessage);
    }
  }

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving) {
      return;
    }

    setGeneralError(null);
    setLastSaved(null);
    setErrors({});
    setSaving(true);
    try {
      const split = await createSplit({
        packageProductId: packageProduct?.id ?? null,
        packageQuantity:
          packageQuantity === "" ? null : Number(packageQuantity),
        unitProductId: unitProduct?.id ?? null,
        unitsPerPackage:
          unitsPerPackage === "" ? null : Number(unitsPerPackage),
      });
      setLastSaved(split);
      // Focus first: leaving a field makes Mantine's NumberInput emit its old value again,
      // which would undo the clearing below if it came after it
      packageInputRef.current?.focus();
      setPackageText("");
      setPickedPackage(null);
      setPackageQuantity(1);
      setUnitText("");
      setPickedUnit(null);
      setUnitsPerPackage("");
    } catch (error) {
      if (error instanceof ValidationError) {
        const fieldErrors = { ...error.errors };
        if (
          fieldErrors.packageProductId &&
          packageProduct === null &&
          packageText.trim() !== ""
        ) {
          fieldErrors.packageProductId = [
            notChosenMessage(products, packageText),
          ];
        }
        if (
          fieldErrors.unitProductId &&
          unitProduct === null &&
          unitText.trim() !== ""
        ) {
          fieldErrors.unitProductId = [notChosenMessage(products, unitText)];
        }
        showFieldErrors(fieldErrors);
      } else {
        setGeneralError(getErrorMessage(error));
      }
      return;
    } finally {
      setSaving(false);
    }

    // The stock shown for the next split must include the one just saved
    try {
      setProducts(await getProducts());
    } catch (error) {
      setGeneralError(getErrorMessage(error));
    }
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <Stack gap="md">
        {generalError && <Alert color="red">{generalError}</Alert>}
        {lastSaved && <SplitSavedAlert split={lastSaved} />}
        <ProductPicker
          label="Paquete que abre"
          products={products}
          text={packageText}
          product={packageProduct}
          onChange={(text, picked) => {
            setPackageText(text);
            setPickedPackage(picked);
            // The errors for the cost and for choosing the same product twice also depend on the package
            clearFieldErrors(
              "packageProductId",
              "packageQuantity",
              "unitProductId",
            );
          }}
          onPick={() => packageQuantityInputRef.current?.select()}
          error={errors.packageProductId?.[0]}
          inputRef={packageInputRef}
        />
        <NumberInput
          ref={packageQuantityInputRef}
          label="Cantidad de paquetes"
          allowDecimal={false}
          allowNegative={false}
          // Beyond 9 digits the value no longer fits the API's integer
          isAllowed={({ value }) => value.length <= 9}
          hideControls
          value={packageQuantity}
          onChange={(value) => {
            setPackageQuantity(value);
            // The limit of units also depends on how many packages are opened
            clearFieldErrors("packageQuantity", "unitsPerPackage");
          }}
          error={errors.packageQuantity?.[0]}
        />
        <ProductPicker
          label="Producto suelto"
          products={products}
          text={unitText}
          product={unitProduct}
          onChange={(text, picked) => {
            setUnitText(text);
            setPickedUnit(picked);
            clearFieldErrors("unitProductId");
          }}
          onPick={() => unitsPerPackageInputRef.current?.focus()}
          error={errors.unitProductId?.[0]}
          inputRef={unitInputRef}
          autoFocus={false}
        />
        <NumberInput
          ref={unitsPerPackageInputRef}
          label="Unidades por paquete"
          allowDecimal={false}
          allowNegative={false}
          isAllowed={({ value }) => value.length <= 9}
          hideControls
          value={unitsPerPackage}
          onChange={(value) => {
            setUnitsPerPackage(value);
            clearFieldErrors("unitsPerPackage");
          }}
          error={errors.unitsPerPackage?.[0]}
        />
        {packageProduct && unitProduct && (
          <Stack gap="xs">
            <Text fw={500}>Resumen</Text>
            <SplitSummaryLine
              product={packageProduct}
              movementLabel="Salida"
              quantity={packagesOut}
              stockAfter={stockAfterOutbound}
            />
            <SplitSummaryLine
              product={unitProduct}
              movementLabel="Ingreso"
              quantity={unitsIn}
              stockAfter={stockAfterInbound}
            />
            {packageSummary !== null && packagesOut !== null && (
              <Text size="sm">
                Costo: {splitCostText(packageSummary, packagesOut)}
              </Text>
            )}
          </Stack>
        )}
        <Button type="submit" loading={saving}>
          Guardar fraccionamiento
        </Button>
      </Stack>
    </form>
  );
}

function splitCostText(
  summary: StockSummaryResponse,
  packages: number,
): string {
  if (
    summary.lastInboundQuantity === null ||
    summary.lastInboundTotalCost === null ||
    summary.lastInboundMovementDate === null
  ) {
    return `${formatMoney(0)} · el paquete no tiene ingresos registrados`;
  }

  const cost = packagesCost(
    summary.lastInboundTotalCost,
    summary.lastInboundQuantity,
    packages,
  );
  return `${formatMoney(cost)} · según el ingreso del ${formatShortDate(summary.lastInboundMovementDate)}`;
}

type SplitSummaryLineProps = {
  product: ProductWithStockResponse;
  movementLabel: string;
  quantity: number | null;
  stockAfter: (stock: number, quantity: number) => number;
};

function SplitSummaryLine({
  product,
  movementLabel,
  quantity,
  stockAfter,
}: SplitSummaryLineProps) {
  if (quantity === null) {
    return (
      <Text size="sm" style={{ overflowWrap: "anywhere" }}>
        {product.name} · Stock actual: {formatQuantity(product.stock)}
      </Text>
    );
  }

  const after = stockAfter(product.stock, quantity);
  return (
    <Text size="sm" style={{ overflowWrap: "anywhere" }}>
      {product.name} · {movementLabel}: {formatQuantity(quantity)} ·{" "}
      <Text span inherit c={after < 0 ? "red" : undefined}>
        Stock: {formatQuantity(product.stock)} → {formatQuantity(after)}
      </Text>
    </Text>
  );
}

export default SplitForm;
