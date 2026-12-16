import { describe, expect, it } from "vitest";
import { lineAmount, saleTotal } from "./sales.ts";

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
