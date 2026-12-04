import { describe, expect, it } from "vitest";
import { formatMoney, fromThousandths, toThousandths } from "./money.ts";

// Only non-negative amounts with at most three decimals reach this function.
describe("toThousandths", () => {
  it("converts an amount with two decimals to thousandths", () => {
    const amount = 12.34;

    const thousandths = toThousandths(amount);

    expect(thousandths).toBe(12340);
  });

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

  it("converts the largest number of thousandths that can arrive", () => {
    const thousandths = 9999990;

    const amount = fromThousandths(thousandths);

    expect(amount).toBe(9999.99);
  });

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
});

describe("formatMoney", () => {
  it("formats thousandths as bolivianos with two decimals", () => {
    const thousandths = 12340;

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 12,34");
  });

  it("keeps the trailing zero of the cents", () => {
    const thousandths = 12500;

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 12,50");
  });

  it("shows two zero decimals for a whole amount", () => {
    const thousandths = 12000;

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 12,00");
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

  it("formats exactly one boliviano", () => {
    const thousandths = 1000;

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 1,00");
  });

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

  it("formats back an amount converted with toThousandths", () => {
    const thousandths = toThousandths(19.99);

    const text = formatMoney(thousandths);

    expect(text).toBe("Bs 19,99");
  });

  it.each([
    { thousandths: 12340, fractionDigits: 3, expected: "Bs 12,340" },
    { thousandths: 70, fractionDigits: 3, expected: "Bs 0,070" },
    { thousandths: 12340, fractionDigits: 4, expected: "Bs 12,3400" },
  ])(
    "pads with zeros when asked for more decimals than the amount has: $thousandths with $fractionDigits -> $expected",
    ({ thousandths, fractionDigits, expected }) => {
      const text = formatMoney(thousandths, fractionDigits);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 12345, fractionDigits: 3, expected: "Bs 12,345" },
    { thousandths: 5, fractionDigits: 3, expected: "Bs 0,005" },
  ])(
    "shows the fraction of a cent when the decimals allow it: $thousandths with $fractionDigits -> $expected",
    ({ thousandths, fractionDigits, expected }) => {
      const text = formatMoney(thousandths, fractionDigits);

      expect(text).toBe(expected);
    },
  );

  it("shows no decimal separator with zero decimals", () => {
    const thousandths = 12000;

    const text = formatMoney(thousandths, 0);

    expect(text).toBe("Bs 12");
  });

  it("keeps the trailing zero with one decimal", () => {
    const thousandths = 12000;

    const text = formatMoney(thousandths, 1);

    expect(text).toBe("Bs 12,0");
  });

  it.each([
    { thousandths: 12340, fractionDigits: 1, expected: "Bs 12,3" },
    { thousandths: 12344, fractionDigits: 2, expected: "Bs 12,34" },
  ])(
    "rounds down when the hidden digits are below half: $thousandths with $fractionDigits -> $expected",
    ({ thousandths, fractionDigits, expected }) => {
      const text = formatMoney(thousandths, fractionDigits);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 12670, fractionDigits: 0, expected: "Bs 13" },
    { thousandths: 12670, fractionDigits: 1, expected: "Bs 12,7" },
    { thousandths: 12346, fractionDigits: 2, expected: "Bs 12,35" },
  ])(
    "rounds up when the hidden digits are above half: $thousandths with $fractionDigits -> $expected",
    ({ thousandths, fractionDigits, expected }) => {
      const text = formatMoney(thousandths, fractionDigits);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 12500, fractionDigits: 0, expected: "Bs 13" },
    { thousandths: 1150, fractionDigits: 1, expected: "Bs 1,2" },
    { thousandths: 12350, fractionDigits: 1, expected: "Bs 12,4" },
    { thousandths: 12345, fractionDigits: 2, expected: "Bs 12,35" },
    { thousandths: 12345.5, fractionDigits: 3, expected: "Bs 12,346" },
  ])(
    "rounds an exact half up: $thousandths with $fractionDigits -> $expected",
    ({ thousandths, fractionDigits, expected }) => {
      const text = formatMoney(thousandths, fractionDigits);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 999990, fractionDigits: 0, expected: "Bs 1.000" },
    { thousandths: 999990, fractionDigits: 1, expected: "Bs 1.000,0" },
    { thousandths: 999997, fractionDigits: 2, expected: "Bs 1.000,00" },
  ])(
    "adds the thousands separator when rounding up reaches one thousand: $thousandths with $fractionDigits -> $expected",
    ({ thousandths, fractionDigits, expected }) => {
      const text = formatMoney(thousandths, fractionDigits);

      expect(text).toBe(expected);
    },
  );

  it.each([
    { thousandths: 490, fractionDigits: 0, expected: "Bs 0" },
    { thousandths: 40, fractionDigits: 1, expected: "Bs 0,0" },
    { thousandths: 4, fractionDigits: 2, expected: "Bs 0,00" },
  ])(
    "rounds an amount too small for the decimals shown down to zero: $thousandths with $fractionDigits -> $expected",
    ({ thousandths, fractionDigits, expected }) => {
      const text = formatMoney(thousandths, fractionDigits);

      expect(text).toBe(expected);
    },
  );
});
