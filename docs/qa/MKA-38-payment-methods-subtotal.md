# QA report: Ver ventas, subtotals by payment method

- **Date:** 26/12/2026
- **URL:** http://localhost:5130/ventas (sales prepared at http://localhost:5130/ventas/registrar)
- **Data that already existed:** 115 products and sales #1 to #19, dated 30/11, 11/12, 13/12, 17/12 and 18/12/2026. There were no sales on 26/12 or 09/12. Every existing sale shows "Efectivo" or "Pagó por QR" in the "Pago" column; none lacks a payment method.
- **Data created by this session:** sales #20, #21, #22, #26 and #27 dated 26/12/2026, and #23, #24 and #25 dated 09/12/2026.

## Summary

5 findings: 1 High, 1 Medium, 3 Low.

- **F1 (High):** a sale saved with the payment left blank is recorded as "Efectivo" and added to the cash subtotal. The rule "sales without a payment method are not in the subtotals" never applies to sales entered through the form.
- **F2 (Medium):** a sale paid part in cash and part by QR cannot be recorded, so its full amount goes to one subtotal.
- **F3, F4, F5 (Low):** the chosen date is lost on going back or reloading, an open list does not update, and the subtotals are hard to read.

The arithmetic is correct. The subtotals matched a manual sum of the rows on every date with sales:

| Date | Sales | "Total vendido" | "Efectivo" | "QR" |
| --- | --- | --- | --- | --- |
| 30/11/2026 | 1 | Bs 14,00 | Bs 0,00 | Bs 14,00 |
| 09/12/2026 | 3 | Bs 179.999,90 | Bs 89.999,90 | Bs 90.000,00 |
| 11/12/2026 | 1 | Bs 75,00 | Bs 75,00 | Bs 0,00 |
| 13/12/2026 | 7 | Bs 154,60 | Bs 143,10 | Bs 11,50 |
| 17/12/2026 | 2 | Bs 6,00 | Bs 6,00 | Bs 0,00 |
| 18/12/2026 | 8 | Bs 79,20 | Bs 59,00 | Bs 20,20 |
| 26/12/2026 | 5 | Bs 16,60 | Bs 14,50 | Bs 2,10 |

Also checked, with no problem found:

- The cash subtotal uses the sale total, not the amount handed over (Bs 6,50 paid with Bs 10,00 adds Bs 6,50).
- Amounts rounded to 10 cents on products sold by the gram add up correctly.
- A day with only cash or only QR shows the other method as "Bs 0,00".
- A day without sales shows no subtotals, only "No hay ventas en la fecha elegida."
- An empty date ("Complete la fecha para ver sus ventas.") and a future date ("La fecha no puede ser posterior a hoy.") give clear messages.
- Changing the date three times quickly ends on the right figures.
- Double click and double Enter on "Guardar venta" save one sale only.

**Not verified:** that a sale without a payment method is excluded from the subtotals. No such sale exists in the QA data and the form cannot create one. See M1.

## Findings

### F1. A sale with the payment left blank is counted as cash

- **Severity:** High
- **Origin:** `own testing`; the credit sale variation comes from `web research — orders fulfilled but not paid in full`
- **Relevant data:** sale #22 (3 × Huevo unidad, Bs 3,00) and sale #27 (1 × Cebolla kg, Bs 5,00, note "Fiado, paga mañana"). Existing sales such as #14, #15 and #18 also show plain "Efectivo".
- **Steps:**
  1. Open "Registrar venta" and add "Cebolla kg".
  2. Leave "Pagó con" empty and "Pago por QR" unticked. Optionally write "Fiado, paga mañana" in "Nota".
  3. Press "Guardar venta".
  4. Open "Ver ventas" on that date.
- **Expected:** if no payment method was given, the sale is left out of the subtotals, as described for this feature. Otherwise, the form says before saving that a blank payment means cash.
- **Actual:** the sale is saved as "Efectivo" with no warning, and its total is added to "Efectivo: Bs …". Sale #27, which nobody has paid yet, raised it from Bs 9,50 to Bs 14,50. Forgetting to tick "Pago por QR" has the same effect. The only hint is the word "Efectivo" in the confirmation after saving, and "Ver ventas" offers no way to correct the sale.
- **Note for triage:** a blank payment may be a deliberate shortcut for exact cash. If so, the form should say so, and there is still no way to record a sale that has not been paid.

### F2. Outside this screen, form at `/ventas/registrar`: a payment split between cash and QR cannot be recorded

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** any sale. Seen with 3 × Bolsa plastica and "Pagó con" filled in. No split sale was saved, since the form does not allow it.
- **Steps:**
  1. Open "Registrar venta" and add a product.
  2. Type an amount in "Pagó con".
  3. Tick "Pago por QR".
- **Expected:** a way to say how much was paid in cash and how much by QR, or a hint on what to do in that case.
- **Actual:** "Pagó con" is emptied and disabled, so the whole sale is either cash or QR. If a customer pays both ways, both subtotals are wrong for that day, although "Total vendido" is right. The only workaround is to split the products into two sales.

### F3. The chosen date is lost when going back or reloading

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** sales on 09/12, 13/12 and 26/12/2026
- **Steps:**
  1. In "Ver ventas", choose 13/12/2026.
  2. Open "Ver productos" from the menu.
  3. Press the browser's back button.
- **Expected:** the list is still on 13/12/2026.
- **Actual:** it shows today, 26/12/2026, with today's total and subtotals. Loading the page again does the same. The summary does name the date ("5 ventas el 26/12/2026"), but someone checking a past day could copy today's figures.

### F4. An open list does not show sales registered in another tab

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** "Ver ventas" open on 26/12/2026 with 4 sales; sale #27 registered in a second tab
- **Steps:**
  1. Open "Ver ventas" on today's date.
  2. In another tab, register a sale.
  3. Return to the first tab and wait 3 seconds.
- **Expected:** the list, the total and the subtotals include the new sale.
- **Actual:** it still showed "4 ventas", "Total vendido: Bs 11,60" and "Efectivo: Bs 9,50", with no sign of being out of date. Choosing another date and returning updated it to Bs 16,60 and Bs 14,50. The total and subtotals stayed consistent with each other. Confirm with M2, because an automated browser may not signal a tab change as a real one does.

### F5. The subtotals are small and pale

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** any date with sales
- **Steps:**
  1. Open "Ver ventas" on a date with sales.
  2. Read the lines under "Total vendido".
- **Expected:** figures used to check the cash drawer are easy to read for users in their mid-50s.
- **Actual:** "Efectivo: Bs …" and "QR: Bs …" are in light grey and in smaller text than the total, the same style as the product codes. They are easy to miss or misread.

## Manual test cases

### M1. A sale without a payment method is left out of the subtotals

- **Preconditions:** a sale without a payment method, prepared by the developer because the form cannot create one, on a date that also has one cash sale and one QR sale.
- **Steps:**
  1. Open "Ver ventas" on that date.
  2. Compare "Total vendido", "Efectivo" and "QR" with the rows.
  3. Read the "Pago" column of the sale without a method.
- **Expected:** "Total vendido" includes the sale and neither subtotal does. The "Pago" column does not say "Efectivo". The user can tell why the subtotals add up to less than the total.

### M2. The list updates on returning to it in a real browser

- **Preconditions:** "Ver ventas" open on today's date in one tab, "Registrar venta" in another.
- **Steps:**
  1. Register a QR sale in the second tab.
  2. Click the first tab.
- **Expected:** the new sale appears and both "Total vendido" and "QR" increase by its total.

### M3. Reloading with F5 on a past date

- **Preconditions:** sales on a past date.
- **Steps:**
  1. In "Ver ventas", choose the past date.
  2. Press F5.
- **Expected:** the chosen date is kept, or it is obvious that the list went back to today.

### M4. Sales entered with the physical scanner reach the right subtotal

- **Preconditions:** the USB scanner connected and a date without sales.
- **Steps:**
  1. Register 10 sales in a row by scanning: 5 left as cash and 5 with "Pago por QR".
  2. In one of the QR sales, scan another product right after ticking "Pago por QR", without clicking on "Producto".
  3. Open "Ver ventas" on that date.
- **Expected:** 10 sales, each with the intended method, and subtotals that match a manual sum. The scan in step 2 does not untick "Pago por QR".

### M5. The server stops while the list is open

- **Preconditions:** "Ver ventas" open on a date with sales.
- **Steps:**
  1. Stop the server.
  2. Choose another date that has sales.
  3. Start the server and try again.
- **Expected:** a clear message in Spanish saying what happened and what to do. The previous date's total and subtotals are not shown as if they belonged to the new date. The list works again once the server is back.

## Resolution

To be filled in by the developer after triage.

| Finding | Decision (fixed / ticket / discarded) | Ticket or reason |
| --- | --- | --- |
| F1 | discarded | Expected behavior, decided in [#31](https://github.com/javier0097/MarketApp/issues/31): a sale is in cash unless "Pago por QR" is ticked, and "Pagó con" is optional, only to calculate the change. Leaving it empty does not mean the payment is unknown. The sales without a payment method are only the ones recorded before payments were stored; the form always records one |
| F2 | discarded | Not for now. Mixed payments are not supported yet: in [#31](https://github.com/javier0097/MarketApp/issues/31) the note was left as the place to write them down. The note does not change the subtotals, so the whole sale counts in the method it was saved with; "Total vendido" stays right |
| F3 | discarded | Same as F4 of the #35 QA report (`MKA-35-sale-list.md`): keeping the chosen date in the address is out of this ticket's scope, and choosing it again takes seconds. The summary always says which date the total and the subtotals belong to |
| F4 | discarded | Same as F6 of the #35 QA report (`MKA-35-sale-list.md`): real-time updates are not needed, one person records sales at a time, and the list loads again when it is opened or reloaded. The total and the subtotals come from the same loaded sales, so they always agree with each other |
| F5 | fixed | The subtotals are used to check the cash drawer, so they now have the same size as the total and a darker grey (contrast 7.4 on white, before 3.3). They stay below the total and without bold, to show that they are part of it |

## Manual test results

To be filled in by the developer after running the manual test cases.

| Case | Result (passed / failed / not run) | Decision (fixed / ticket / discarded) | Notes, ticket or reason |
| --- | --- | --- | --- |
| M1 | passed | | Simulated in a test database, removing the payment method from sales already saved. With one cash sale (Bs 25,00), one QR sale (Bs 21,90) and one without a method (Bs 15,40), the summary shows "Total vendido: Bs 62,30", "Efectivo: Bs 25,00" and "QR: Bs 21,90", and "Pago" is empty for the sale without a method. On a date where no sale has a method, only "Total vendido" is shown. The screen does not explain why the subtotals add up to less than the total: accepted in the ticket, because it will rarely happen |
| M2 | not run | discarded | Same case as F4: the list is not meant to update by itself when returning to its tab. It loads again when it is opened or reloaded |
| M3 | not run | discarded | Same case as F3: reloading goes back to today by decision, and the summary says which date the amounts belong to |
| M4 | not run | discarded | Not related to this ticket: it tests the sale form with the scanner, and the form did not change. The subtotals only add up the sales already saved, however their products were entered |
| M5 | passed | | Simulated by stopping and starting a test server. With it stopped, choosing another date shows "No se pudo conectar con el sistema. Verifique que el servidor esté iniciado." and no total or subtotals. Once it is back, choosing another date loads normally. As in M3 of the #35 QA report (`MKA-35-sale-list.md`), choosing the date that failed again does not retry: another date must be chosen first, or the page reloaded |
