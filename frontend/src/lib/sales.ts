import type { SaleResponse } from "../api/sales.ts";
import { formatDateTime, formatTime, localDate } from "./dates.ts";
import { formatMoney } from "./money.ts";

const tenCents = 100;

// Bs 0,10 is the smallest coin, so each line is charged rounded to it, half up, and never as zero.
export function lineAmount(salePrice: number, quantity: number): number {
  const rounded = Math.round((salePrice * quantity) / tenCents) * tenCents;
  return Math.max(rounded, tenCents);
}

export function saleTotal(
  lines: { salePrice: number; quantity: number }[],
): number {
  return lines.reduce(
    (total, line) => total + lineAmount(line.salePrice, line.quantity),
    0,
  );
}

export function paymentText({
  paymentMethod,
  paidAmount,
}: Pick<SaleResponse, "paymentMethod" | "paidAmount">): string {
  if (paymentMethod === "Qr") {
    return "Pago por QR";
  }
  if (paymentMethod === "Cash") {
    return paidAmount === null
      ? "Efectivo"
      : `Efectivo, pagó con ${formatMoney(paidAmount)}`;
  }
  return "";
}

export function formatRegistered({
  createdAt,
  saleDate,
}: Pick<SaleResponse, "createdAt" | "saleDate">): string {
  return localDate(new Date(createdAt)) === saleDate
    ? formatTime(createdAt)
    : formatDateTime(createdAt);
}
