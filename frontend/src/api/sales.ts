import { request } from "./request.ts";

export type PaymentMethod = "Cash" | "Qr";

export type CreateSaleLineRequest = {
  productId: number;
  quantity: number | null;
};

export type CreateSaleRequest = {
  saleDate: string | null;
  paymentMethod: PaymentMethod;
  paidAmount: number | null;
  note: string;
  lines: CreateSaleLineRequest[];
};

export type SaleLineResponse = {
  movementId: number;
  productId: number;
  productCode: string;
  productName: string;
  quantity: number;
  amount: number;
};

export type SaleResponse = {
  id: number;
  saleDate: string;
  createdAt: string;
  paymentMethod: PaymentMethod | null;
  paidAmount: number | null;
  note: string | null;
  total: number;
  isVoided: boolean;
  lines: SaleLineResponse[];
};

export function getSales(
  date: string,
  signal?: AbortSignal,
): Promise<SaleResponse[]> {
  return request(`/api/sales?date=${date}`, { signal });
}

export function createSale(sale: CreateSaleRequest): Promise<SaleResponse> {
  return request("/api/sales", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(sale),
  });
}

export function voidSale(id: number): Promise<SaleResponse> {
  return request(`/api/sales/${id}/void`, { method: "POST" });
}
