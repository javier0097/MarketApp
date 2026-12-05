// Money travels as integer thousandths of a boliviano; these are the only conversions to and from it.

// Rounding absorbs the float error: 1.001 * 1000 is 1000.9999999999999, which rounds to 1001
export function toThousandths(amount: number): number {
  return Math.round(amount * 1000);
}

export function fromThousandths(thousandths: number): number {
  return thousandths / 1000;
}

// A third decimal is shown only when it is not zero: "Bs 4,50", "Bs 0,042"
export function fractionDigits(thousandths: number): number {
  return Math.round(thousandths) % 10 === 0 ? 2 : 3;
}

// The symbol is added by hand: Intl's currency style prints "Bs", "Bs." or "BOB" depending on the browser
export function formatMoney(thousandths: number): string {
  const digits = fractionDigits(thousandths);
  const numberFormat = new Intl.NumberFormat("es-BO", {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  });
  return `Bs ${numberFormat.format(fromThousandths(thousandths))}`;
}
