import { describe, expect, it } from "vitest";
import {
  formatLastUnitCost,
  formatQuantity,
  packagesCost,
  stockAfterInboundEdit,
} from "./inventory.ts";

describe("formatQuantity", () => {
  it("formats a quantity below ten without separator", () => {
    const quantity = 5;

    const text = formatQuantity(quantity);

    expect(text).toBe("5");
  });

  it("does not add a thousands separator below one thousand", () => {
    const quantity = 999;

    const text = formatQuantity(quantity);

    expect(text).toBe("999");
  });

  it("adds a dot as thousands separator to a four-digit quantity", () => {
    const quantity = 1000;

    const text = formatQuantity(quantity);

    expect(text).toBe("1.000");
  });

  it("separates every group of three digits in large quantities", () => {
    const quantity = 1234567;

    const text = formatQuantity(quantity);

    expect(text).toBe("1.234.567");
  });
});

// Same cases as SplitHelperTests in the backend, which computes the cost that is saved
describe("packagesCost", () => {
  it.each([
    { lotCost: 12000, lotQuantity: 4, packages: 1, expected: 3000 },
    { lotCost: 12000, lotQuantity: 4, packages: 3, expected: 9000 },
    { lotCost: 42000, lotQuantity: 6, packages: 1, expected: 7000 },
  ])(
    "returns the proportional cost when the lot divides exactly: $packages of $lotQuantity for $lotCost",
    ({ lotCost, lotQuantity, packages, expected }) => {
      const cost = packagesCost(lotCost, lotQuantity, packages);

      expect(cost).toBe(expected);
    },
  );

  it.each([
    { lotCost: 10000, lotQuantity: 3, packages: 1, expected: 3333 },
    { lotCost: 1000, lotQuantity: 7, packages: 4, expected: 571 },
  ])(
    "rounds down when the fraction of a thousandth is below half: $packages of $lotQuantity for $lotCost",
    ({ lotCost, lotQuantity, packages, expected }) => {
      const cost = packagesCost(lotCost, lotQuantity, packages);

      expect(cost).toBe(expected);
    },
  );

  it.each([
    { lotCost: 10000, lotQuantity: 3, packages: 2, expected: 6667 },
    { lotCost: 1000, lotQuantity: 7, packages: 1, expected: 143 },
  ])(
    "rounds up when the fraction of a thousandth is above half: $packages of $lotQuantity for $lotCost",
    ({ lotCost, lotQuantity, packages, expected }) => {
      const cost = packagesCost(lotCost, lotQuantity, packages);

      expect(cost).toBe(expected);
    },
  );

  it.each([
    { lotCost: 5, lotQuantity: 2, packages: 1, expected: 3 },
    { lotCost: 1001, lotQuantity: 2, packages: 1, expected: 501 },
    { lotCost: 12345, lotQuantity: 10, packages: 1, expected: 1235 },
  ])(
    "rounds an exact half thousandth up: $packages of $lotQuantity for $lotCost",
    ({ lotCost, lotQuantity, packages, expected }) => {
      const cost = packagesCost(lotCost, lotQuantity, packages);

      expect(cost).toBe(expected);
    },
  );

  it.each([
    { lotCost: 12000, lotQuantity: 4, packages: 6, expected: 18000 },
    { lotCost: 10000, lotQuantity: 3, packages: 4, expected: 13333 },
    { lotCost: 10000, lotQuantity: 3, packages: 5, expected: 16667 },
  ])(
    "computes the cost of more packages than the lot contains: $packages of $lotQuantity for $lotCost",
    ({ lotCost, lotQuantity, packages, expected }) => {
      const cost = packagesCost(lotCost, lotQuantity, packages);

      expect(cost).toBe(expected);
    },
  );
});

describe("stockAfterInboundEdit", () => {
  it("adds only the difference when the inbound quantity is raised", () => {
    const stock = 20;
    const oldQuantity = 10;
    const newQuantity = 15;

    const result = stockAfterInboundEdit(stock, oldQuantity, newQuantity);

    expect(result).toBe(25);
  });

  it("returns a negative stock when more was sold than the lowered quantity allows", () => {
    const stock = 2;
    const oldQuantity = 10;
    const newQuantity = 5;

    const result = stockAfterInboundEdit(stock, oldQuantity, newQuantity);

    expect(result).toBe(-3);
  });

  it("starts from a stock that is already negative", () => {
    const stock = -3;
    const oldQuantity = 5;
    const newQuantity = 12;

    const result = stockAfterInboundEdit(stock, oldQuantity, newQuantity);

    expect(result).toBe(4);
  });
});

describe("formatLastUnitCost", () => {
  it("shows that there are no previous inbounds when the quantity is null", () => {
    const summary = { lastInboundQuantity: null, lastInboundTotalCost: 12500 };

    const text = formatLastUnitCost(summary);

    expect(text).toBe("Sin ingresos anteriores");
  });

  it("shows that there are no previous inbounds when the total cost is null", () => {
    const summary = { lastInboundQuantity: 10, lastInboundTotalCost: null };

    const text = formatLastUnitCost(summary);

    expect(text).toBe("Sin ingresos anteriores");
  });

  // 10000 / 3 = 3333.33, 20000 / 3 = 6666.67 and 250 / 20 = 12.5 thousandths
  it.each([
    { quantity: 3, totalCost: 10000, expected: "Bs 3,333" },
    { quantity: 3, totalCost: 20000, expected: "Bs 6,667" },
    { quantity: 20, totalCost: 250, expected: "Bs 0,013" },
  ])(
    "divides the total cost by the quantity and rounds to the nearest thousandth: $totalCost / $quantity -> $expected",
    ({ quantity, totalCost, expected }) => {
      const summary = {
        lastInboundQuantity: quantity,
        lastInboundTotalCost: totalCost,
      };

      const text = formatLastUnitCost(summary);

      expect(text).toBe(expected);
    },
  );
});
