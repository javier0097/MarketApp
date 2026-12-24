import { Alert, Text } from "@mantine/core";
import type { SplitResponse } from "../api/inventoryMovements.ts";
import { formatQuantity } from "../lib/inventory.ts";

function SplitSavedAlert({ split }: { split: SplitResponse }) {
  return (
    <Alert
      color="green"
      title="Fraccionamiento guardado"
      style={{ overflowWrap: "anywhere" }}
    >
      <Text size="sm">
        {split.packages.productName} · Salida:{" "}
        {formatQuantity(split.packages.quantity)}
      </Text>
      <Text size="sm">
        {split.units.productName} · Ingreso:{" "}
        {formatQuantity(split.units.quantity)}
      </Text>
    </Alert>
  );
}

export default SplitSavedAlert;
