import { request } from "./request.ts";

export type SaveOpeningBalanceRequest = {
  date: string;
  amount: number | null;
};

export type OpeningBalanceResponse = {
  date: string;
  amount: number | null;
};

export function getOpeningBalance(
  date: string,
  signal?: AbortSignal,
): Promise<OpeningBalanceResponse> {
  return request(`/api/opening-balances?date=${date}`, { signal });
}

export function saveOpeningBalance(
  balance: SaveOpeningBalanceRequest,
): Promise<OpeningBalanceResponse> {
  return request("/api/opening-balances", {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(balance),
  });
}
