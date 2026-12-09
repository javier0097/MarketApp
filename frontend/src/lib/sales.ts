const tenCents = 100;

// Bs 0,10 is the smallest coin, so each line is charged rounded to it, half up, and never as zero.
// The backend applies the same rule when it saves the sale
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
