import { describe, expect, it } from "vitest";
import {
  formatMoney,
  fractionDigits,
  fromThousandths,
  toThousandths,
} from "./money.ts";

// Only non-negative amounts with at most three decimals reach this function.
describe("toThousandths", () => {
  it("converts an amount with two decimals to thousandths", () => {
    const amount = 12.34;

    const thousandths = toThousandths(amount);

    expect(thousandths).toBe(12340);
  });

  it.each([
    { amount: 12.345, expected: 12345 },
    { amount: 12.305, expected: 12305 },
    { amount: 12.005, expected: 12005 },
  ])(
    "converts an amount with three decimals to thousandths: $amount -> $expected",
    ({ amount, expected }) => {
      const thousandths = toThousandths(amount);

      expect(thousandths).toBe(expected);
    },
  );

  it("converts an amount with one decimal to thousandths", () => {
    const amount = 12.5;

    const thousandths = toThousandths(amount);

    expect(thousandths).toBe(12500);
  });

  it("converts a whole amount to thousandths", () => {
    const amount = 12;

    const thousandths = toThousandths(amount);

    expect(thousandths).toBe(12000);
  });

  it("converts zero to zero thousandths", () => {
    const amount = 0;

    const thousandths = toThousandths(amount);

    expect(thousandths).toBe(0);
  });

  it.each([
    { amount: 0.01, expected: 10 },
    { amount: 0.1, expected: 100 },
    { amount: 0.99, expected: 990 },
  ])(
    "converts an amount below one boliviano: $amount -> $expected",
    ({ amount, expected }) => {
      const thousandths = toThousandths(amount);

      expect(thousandths).toBe(expected);
    },
  );

  it.each([
    { amount: 0.001, expected: 1 },
    { amount: 0.005, expected: 5 },
    { amount: 0.125, expected: 125 },
    { amount: 0.999, expected: 999 },
  ])(
    "converts an amount with three decimals below one boliviano: $amount -> $expected",
    ({ amount, expected }) => {
      const thousandths = toThousandths(amount);

      expect(thousandths).toBe(expected);
    },
  );

  // In binary floating point, amount * 1000 lands just below the right value
  // (1.001 * 1000 === 1000.9999999999999), so cutting off the decimals loses a thousandth.
  it.each([
    { amount: 1.001, expected: 1001 },
    { amount: 1.005, expected: 1005 },
    { amount: 1.015, expected: 1015 },
  ])(
    "returns the exact thousandths when multiplying by 1000 falls just below them: $amount -> $expected",
    ({ amount, expected }) => {
      const thousandths = toThousandths(amount);

      expect(thousandths).toBe(expected);
    },
  );

  // Here amount * 1000 lands just above the right value
  // (2.007 * 1000 === 2007.0000000000002), so rounding up adds a thousandth.
  it.each([
    { amount: 2.007, expected: 2007 },
    { amount: 2.035, expected: 2035 },
  ])(
    "returns the exact thousandths when multiplying by 1000 falls just above them: $amount -> $expected",
    ({ amount, expected }) => {
      const thousandths = toThousandths(amount);

      expect(thousandths).toBe(expected);
    },
  );

  it.each([
    { amount: 9999.99, expected: 9999990 },
    { amount: 1234567.89, expected: 1234567890 },
    { amount: 1234567.891, expected: 1234567891 },
  ])(
    "converts a large amount to thousandths: $amount -> $expected",
    ({ amount, expected }) => {
      const thousandths = toThousandths(amount);

      expect(thousandths).toBe(expected);
    },
  );
});

describe("fromThousandths", () => {
  it("converts thousandths to an amount with two decimals", () => {
    const thousandths = 12340;

    const amount = fromThousandths(thousandths);

    expect(amount).toBe(12.34);
  });

  it.each([
    { thousandths: 12345, expected: 12.345 },
    { thousandths: 12305, expected: 12.305 },
    { thousandths: 12005, expected: 12.005 },
  ])(
    "converts thousandths to an amount with three decimals: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const amount = fromThousandths(thousandths);

      expect(amount).toBe(expected);
    },
  );

  it("converts thousandths to an amount with one decimal", () => {
    const thousandths = 12500;

    const amount = fromThousandths(thousandths);

    expect(amount).toBe(12.5);
  });

  it("converts thousandths to a whole amount", () => {
    const thousandths = 12000;

    const amount = fromThousandths(thousandths);

    expect(amount).toBe(12);
  });

  it("converts zero thousandths to zero", () => {
    const thousandths = 0;

    const amount = fromThousandths(thousandths);

    expect(amount).toBe(0);
  });

  it.each([
    { thousandths: 10, expected: 0.01 },
    { thousandths: 100, expected: 0.1 },
    { thousandths: 990, expected: 0.99 },
  ])(
    "converts an amount below one boliviano: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const amount = fromThousandths(thousandths);

      expect(amount).toBe(expected);
    },
  );

  it.each([
    { thousandths: 1, expected: 0.001 },
    { thousandths: 5, expected: 0.005 },
    { thousandths: 125, expected: 0.125 },
    { thousandths: 999, expected: 0.999 },
  ])(
    "converts an amount with three decimals below one boliviano: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const amount = fromThousandths(thousandths);

      expect(amount).toBe(expected);
    },
  );

  it("converts exactly one boliviano", () => {
    const thousandths = 1000;

    const amount = fromThousandths(thousandths);

    expect(amount).toBe(1);
  });

  // toBe requires the exact decimal value: a result with floating point
  // residue, even in its last digit, loses the comparison.
  it.each([
    { thousandths: 70, expected: 0.07 },
    { thousandths: 290, expected: 0.29 },
    { thousandths: 570, expected: 0.57 },
    { thousandths: 1100, expected: 1.1 },
    { thousandths: 1150, expected: 1.15 },
    { thousandths: 4350, expected: 4.35 },
    { thousandths: 19990, expected: 19.99 },
  ])(
    "returns the exact amount without floating point residue: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const amount = fromThousandths(thousandths);

      expect(amount).toBe(expected);
    },
  );

  it.each([
    { thousandths: 9999990, expected: 9999.99 },
    { thousandths: 1234567890, expected: 1234567.89 },
    { thousandths: 1234567891, expected: 1234567.891 },
  ])(
    "converts a large number of thousandths: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const amount = fromThousandths(thousandths);

      expect(amount).toBe(expected);
    },
  );

  it.each([
    { thousandths: 10 },
    { thousandths: 570 },
    { thousandths: 1150 },
    { thousandths: 19990 },
  ])(
    "gets the original thousandths back when converted with toThousandths: $thousandths",
    ({ thousandths }) => {
      const amount = fromThousandths(thousandths);

      expect(toThousandths(amount)).toBe(thousandths);
    },
  );

  it.each([
    { thousandths: 1 },
    { thousandths: 5 },
    { thousandths: 1005 },
    { thousandths: 12345 },
    { thousandths: 19999 },
  ])(
    "gets the original thousandths with three decimals back when converted with toThousandths: $thousandths",
    ({ thousandths }) => {
      const amount = fromThousandths(thousandths);

      expect(toThousandths(amount)).toBe(thousandths);
    },
  );
});

// fractionDigits' two- and three-decimal cases are covered by formatMoney, which needs them anyway;
// these cover only how rounding changes its answer.
describe("fractionDigits", () => {
  it.each([
    { thousandths: 12339.6, expected: 2 },
    { thousandths: 12339.5, expected: 2 },
    { thousandths: 12340.4, expected: 2 },
  ])(
    "returns two when rounding leaves the third decimal at zero: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const digits = fractionDigits(thousandths);

      expect(digits).toBe(expected);
    },
  );
});

// Only non-negative numbers of thousandths reach this function; they can have decimals.
describe("formatMoney", () => {
  it("shows two decimals when the third decimal is zero", () => {
    const thousandths = 12340;

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 12,34");
  });

  it("keeps the trailing zero of the cents", () => {
    const thousandths = 12500;

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 12,50");
  });

  it("formats zero thousandths", () => {
    const thousandths = 0;

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 0,00");
  });

  it.each([
    { thousandths: 10, expected: "Bs 0,01" },
    { thousandths: 100, expected: "Bs 0,10" },
    { thousandths: 990, expected: "Bs 0,99" },
  ])(
    "shows a leading zero for amounts below one boliviano: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const text = formatMoney(thousandths);

      expect(text).toBe(expected);
    },
  );

  it("does not add a thousands separator below one thousand", () => {
    const thousandths = 999990;

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 999,99");
  });

  it.each([
    { thousandths: 1000000, expected: "Bs 1.000,00" },
    { thousandths: 1234560, expected: "Bs 1.234,56" },
    { thousandths: 9999990, expected: "Bs 9.999,99" },
  ])(
    "adds a dot as thousands separator from one thousand: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const text = formatMoney(thousandths);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 100000000, expected: "Bs 100.000,00" },
    { thousandths: 999999990, expected: "Bs 999.999,99" },
    { thousandths: 1000000000, expected: "Bs 1.000.000,00" },
    { thousandths: 1234567890, expected: "Bs 1.234.567,89" },
  ])(
    "separates every group of three digits in large amounts: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const text = formatMoney(thousandths);

      expect(text).toBe(expected);
    },
  );

  it("separates the currency from the amount with a regular space", () => {
    const thousandths = 12500;

    const text = formatMoney(thousandths);

    expect(text.slice(0, 3)).toBe("Bs ");
  });

  it.each([
    { thousandths: 12345, expected: "Bs 12,345" },
    { thousandths: 12305, expected: "Bs 12,305" },
    { thousandths: 12005, expected: "Bs 12,005" },
  ])(
    "shows three decimals when the third decimal is not zero: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const text = formatMoney(thousandths);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 12345.4, expected: "Bs 12,345" },
    { thousandths: 12344.1, expected: "Bs 12,344" },
  ])(
    "rounds a fraction of a thousandth below half down: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const text = formatMoney(thousandths);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 12345.6, expected: "Bs 12,346" },
    { thousandths: 12344.9, expected: "Bs 12,345" },
  ])(
    "rounds a fraction of a thousandth above half up: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const text = formatMoney(thousandths);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 0.5, expected: "Bs 0,001" },
    { thousandths: 12344.5, expected: "Bs 12,345" },
    { thousandths: 12345.5, expected: "Bs 12,346" },
    { thousandths: 1004.5, expected: "Bs 1,005" },
  ])(
    "rounds an exact half of a thousandth up: $thousandths -> $expected",
    ({ thousandths, expected }) => {
      const text = formatMoney(thousandths);

      expect(text).toBe(expected);
    },
  );
});
