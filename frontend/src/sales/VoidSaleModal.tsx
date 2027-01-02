import { useEffect, useState } from "react";
import { Alert, Stack, Text } from "@mantine/core";
import { getErrorMessage } from "../api/errors.ts";
import { getStockSummary } from "../api/inventoryMovements.ts";
import {
  voidSale,
  type SaleLineResponse,
  type SaleResponse,
} from "../api/sales.ts";
import ConfirmModal from "../components/ConfirmModal.tsx";
import { formatQuantity, stockAfterInbound } from "../lib/inventory.ts";
import { formatMoney } from "../lib/money.ts";

type LineWithStock = SaleLineResponse & { stock: number };

type VoidSaleModalProps = {
  sale: SaleResponse;
  onVoided: (sale: SaleResponse) => void;
  onCancel: () => void;
};

function VoidSaleModal({ sale, onVoided, onCancel }: VoidSaleModalProps) {
  const [lines, setLines] = useState<LineWithStock[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [voiding, setVoiding] = useState(false);

  useEffect(() => {
    const controller = new AbortController();

    async function loadStock() {
      try {
        setLines(
          await Promise.all(
            sale.lines.map(async (line) => {
              const { stock } = await getStockSummary(
                line.productId,
                controller.signal,
              );
              return { ...line, stock };
            }),
          ),
        );
      } catch (error) {
        if (!controller.signal.aborted) {
          setError(getErrorMessage(error));
        }
      }
    }

    loadStock();
    return () => controller.abort();
  }, [sale.lines]);

  async function confirmVoid() {
    setError(null);
    setVoiding(true);
    try {
      onVoided(await voidSale(sale.id));
    } catch (error) {
      setError(getErrorMessage(error));
      setVoiding(false);
    }
  }

  return (
    <ConfirmModal
      opened
      title={`¿Anular la venta #${sale.id}?`}
      confirmLabel="Anular venta"
      confirmDisabled={lines === null}
      confirming={voiding}
      onConfirm={confirmVoid}
      onCancel={onCancel}
    >
      <Stack gap="md">
        <Text>
          La venta de {formatMoney(sale.total)} dejará de contar en los totales
          de su día y sus productos volverán al stock. No se puede deshacer.
        </Text>
        {lines !== null ? (
          <Stack gap="xs">
            {lines.map((line) => (
              <StockChange key={line.movementId} line={line} />
            ))}
          </Stack>
        ) : (
          error === null && (
            <Text size="sm">Cargando el stock de los productos…</Text>
          )
        )}
        {error !== null && <Alert color="red">{error}</Alert>}
      </Stack>
    </ConfirmModal>
  );
}

function StockChange({ line }: { line: LineWithStock }) {
  const after = stockAfterInbound(line.stock, line.quantity);
  return (
    <Text size="sm" style={{ overflowWrap: "anywhere" }}>
      {line.productName} ·{" "}
      <Text span inherit c={after < 0 ? "red" : undefined}>
        Stock: {formatQuantity(line.stock)} → {formatQuantity(after)}
      </Text>
    </Text>
  );
}

export default VoidSaleModal;
