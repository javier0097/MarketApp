import { Alert, Text } from "@mantine/core";
import type { SaleResponse } from "../api/sales.ts";
import { formatDate } from "../lib/dates.ts";
import { formatMoney } from "../lib/money.ts";

function paymentText({ paymentMethod, paidAmount }: SaleResponse): string {
  if (paymentMethod === "Qr") {
    return "Pago por QR";
  }
  return paidAmount === null
    ? "Efectivo"
    : `Efectivo, pagó con ${formatMoney(paidAmount)}`;
}

function SaleSavedAlert({ sale }: { sale: SaleResponse }) {
  const productCount = sale.lines.length;

  return (
    <Alert color="green" title={`Venta #${sale.id} registrada`}>
      <Text size="lg" fw={700}>
        Total: {formatMoney(sale.total)}
        {sale.paidAmount !== null &&
          ` · Cambio: ${formatMoney(sale.paidAmount - sale.total)}`}
      </Text>
      {productCount} {productCount === 1 ? "producto" : "productos"} ·{" "}
      {paymentText(sale)} · {formatDate(sale.saleDate)}
    </Alert>
  );
}

export default SaleSavedAlert;
