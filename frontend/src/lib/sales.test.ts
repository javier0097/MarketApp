import { describe, expect, it } from "vitest";
import {
  closingBalance,
  formatRegistered,
  lineAmount,
  paymentText,
  saleTotal,
  totalsByPaymentMethod,
} from "./sales.ts";

// Rule: price x quantity, rounded once to a multiple of 100 (a remainder of 50 or more
// goes up), and never less than 100. Price and quantity are always greater than zero.
describe("lineAmount", () => {
  it.each([
    { salePrice: 12500, quantity: 1, expected: 12500 },
    { salePrice: 12500, quantity: 2, expected: 25000 },
    { salePrice: 500, quantity: 7, expected: 3500 },
  ])(
    "returns the price times the quantity when it is already a multiple of ten cents: $salePrice x $quantity -> $expected",
    ({ salePrice, quantity, expected }) => {
      const amount = lineAmount(salePrice, quantity);

      expect(amount).toBe(expected);
    },
  );

  it.each([
    { salePrice: 1201, quantity: 1, expected: 1200 },
    { salePrice: 1249, quantity: 1, expected: 1200 },
    { salePrice: 1240, quantity: 3, expected: 3700 },
  ])(
    "rounds down when less than five cents remain above a multiple of ten cents: $salePrice x $quantity -> $expected",
    ({ salePrice, quantity, expected }) => {
      const amount = lineAmount(salePrice, quantity);

      expect(amount).toBe(expected);
    },
  );

  it.each([
    { salePrice: 1250, quantity: 3, expected: 3800 },
    { salePrice: 1050, quantity: 1, expected: 1100 },
    { salePrice: 850, quantity: 3, expected: 2600 },
  ])(
    "rounds up when exactly five cents remain above a multiple of ten cents: $salePrice x $quantity -> $expected",
    ({ salePrice, quantity, expected }) => {
      const amount = lineAmount(salePrice, quantity);

      expect(amount).toBe(expected);
    },
  );

  it.each([
    { salePrice: 1251, quantity: 1, expected: 1300 },
    { salePrice: 1299, quantity: 1, expected: 1300 },
    { salePrice: 1260, quantity: 3, expected: 3800 },
  ])(
    "rounds up when more than five cents remain above a multiple of ten cents: $salePrice x $quantity -> $expected",
    ({ salePrice, quantity, expected }) => {
      const amount = lineAmount(salePrice, quantity);

      expect(amount).toBe(expected);
    },
  );

  // Bs 1,245 rounded once gives Bs 1,20. Rounding first to the cent (Bs 1,25)
  // and then to ten cents would give Bs 1,30.
  it.each([
    { salePrice: 1245, quantity: 1, expected: 1200 },
    { salePrice: 415, quantity: 3, expected: 1200 },
  ])(
    "rounds the exact amount once and not first to the cent: $salePrice x $quantity -> $expected",
    ({ salePrice, quantity, expected }) => {
      const amount = lineAmount(salePrice, quantity);

      expect(amount).toBe(expected);
    },
  );

  it.each([
    { salePrice: 1249, quantity: 4, expected: 5000 },
    { salePrice: 1025, quantity: 2, expected: 2100 },
  ])(
    "multiplies the price by the quantity before rounding: $salePrice x $quantity -> $expected",
    ({ salePrice, quantity, expected }) => {
      const amount = lineAmount(salePrice, quantity);

      expect(amount).toBe(expected);
    },
  );

  it.each([
    { salePrice: 1, quantity: 1 },
    { salePrice: 42, quantity: 1 },
    { salePrice: 49, quantity: 1 },
    { salePrice: 24, quantity: 2 },
  ])(
    "returns ten cents when the amount would round to zero: $salePrice x $quantity",
    ({ salePrice, quantity }) => {
      const amount = lineAmount(salePrice, quantity);

      expect(amount).toBe(100);
    },
  );
});

describe("saleTotal", () => {
  it("returns zero when there are no lines", () => {
    const total = saleTotal([]);

    expect(total).toBe(0);
  });

  it("adds up the amounts of all the lines", () => {
    const lines = [
      { salePrice: 6500, quantity: 2 },
      { salePrice: 20000, quantity: 3 },
      { salePrice: 500, quantity: 7 },
    ];

    const total = saleTotal(lines);

    expect(total).toBe(76500);
  });

  it("rounds each line before adding them up", () => {
    const lines = [
      { salePrice: 1249, quantity: 1 },
      { salePrice: 1249, quantity: 1 },
    ];

    const total = saleTotal(lines);

    expect(total).toBe(2400);
  });
});

describe("totalsByPaymentMethod", () => {
  it("adds up the sales of each payment method separately", () => {
    const totals = totalsByPaymentMethod([
      { paymentMethod: "Cash", total: 12500 },
      { paymentMethod: "Qr", total: 20000 },
      { paymentMethod: "Cash", total: 7300 },
      { paymentMethod: "Qr", total: 4600 },
    ]);

    expect(totals).toEqual({ cash: 19800, qr: 24600 });
  });

  it("returns zero for qr when all the sales were paid in cash", () => {
    const totals = totalsByPaymentMethod([
      { paymentMethod: "Cash", total: 12500 },
    ]);

    expect(totals).toEqual({ cash: 12500, qr: 0 });
  });

  it("returns zero for cash when all the sales were paid by qr", () => {
    const totals = totalsByPaymentMethod([
      { paymentMethod: "Qr", total: 20000 },
    ]);

    expect(totals).toEqual({ cash: 0, qr: 20000 });
  });

  it("leaves out the sales without a payment method when others have one", () => {
    const totals = totalsByPaymentMethod([
      { paymentMethod: null, total: 3100 },
      { paymentMethod: "Cash", total: 12500 },
      { paymentMethod: "Qr", total: 20000 },
    ]);

    expect(totals).toEqual({ cash: 12500, qr: 20000 });
  });

  it("returns null when no sale has a payment method", () => {
    const totals = totalsByPaymentMethod([
      { paymentMethod: null, total: 3100 },
      { paymentMethod: null, total: 5400 },
    ]);

    expect(totals).toBeNull();
  });

  it("returns null when there are no sales", () => {
    const totals = totalsByPaymentMethod([]);

    expect(totals).toBeNull();
  });
});

describe("closingBalance", () => {
  it("adds the totals of all the sales to the opening balance", () => {
    const balance = closingBalance(200000, [
      { total: 12500 },
      { total: 20000 },
      { total: 7300 },
    ]);

    expect(balance).toBe(239800);
  });

  it("returns the opening balance when there are no sales", () => {
    const balance = closingBalance(200000, []);

    expect(balance).toBe(200000);
  });

  it("returns the total of the sales when the opening balance is zero", () => {
    const balance = closingBalance(0, [{ total: 12500 }, { total: 20000 }]);

    expect(balance).toBe(32500);
  });
});

describe("paymentText", () => {
  it("returns the qr text for a qr payment", () => {
    const text = paymentText({ paymentMethod: "Qr", paidAmount: null });

    expect(text).toBe("Pagó por QR");
  });

  it("returns only the method for a cash payment without a paid amount", () => {
    const text = paymentText({ paymentMethod: "Cash", paidAmount: null });

    expect(text).toBe("Efectivo");
  });

  // The sales loaded from the old version have no payment data
  it("returns an empty text when the payment was not recorded", () => {
    const text = paymentText({ paymentMethod: null, paidAmount: null });

    expect(text).toBe("");
  });

  // formatMoney has its own tests: these only show that the paid amount reaches it.
  it.each([
    { paidAmount: 60000, expected: "Efectivo, pagó con Bs 60,00" },
    { paidAmount: 1234560, expected: "Efectivo, pagó con Bs 1.234,56" },
  ])(
    "adds the formatted paid amount to a cash payment: $paidAmount -> $expected",
    ({ paidAmount, expected }) => {
      const text = paymentText({ paymentMethod: "Cash", paidAmount });

      expect(text).toBe(expected);
    },
  );
});

describe("formatRegistered", () => {
  it("shows only the time when the sale was registered on its sale date", () => {
    const text = formatRegistered({
      createdAt: "2026-11-08T22:05:30Z",
      saleDate: "2026-11-08",
    });

    expect(text).toBe("18:05");
  });

  it("compares the local day of the registration and not its utc day", () => {
    const text = formatRegistered({
      createdAt: "2026-11-09T02:30:00Z",
      saleDate: "2026-11-08",
    });

    expect(text).toBe("22:30");
  });

  it("shows the registration date and time when the sale was registered on a later day", () => {
    const text = formatRegistered({
      createdAt: "2026-11-09T15:20:00Z",
      saleDate: "2026-11-08",
    });

    expect(text).toBe("09/11/2026, 11:20");
  });
});
