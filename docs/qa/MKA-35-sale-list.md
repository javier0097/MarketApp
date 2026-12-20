# QA report: Sales list ("Ventas")

- **Date:** 2026-12-18, 22:02–22:10 local time (Bolivia, UTC-4; the UTC date was already 2026-12-19 during the whole session)
- **URL:** http://localhost:5130/ventas (sales were created at http://localhost:5130/ventas/registrar)
- **Browser:** desktop Chromium, default viewport, then 1366×768. Its locale shows dates as month/day/year.
- **Data that already existed when I started:**
  - 107 products, including `QA30 …`, `QA lista …` and `QA vol …` products from earlier sessions, a product with a 1,000-character name (`Nombre largo 0123…`, `7772106000095`) and one with HTML and emoji in its name (`Galletas María "Clásica" 200g <b>&amp;</b> …`, `7772106000088`).
  - 8 sales. Sales #1, #2, #3, #5, #6, #7 and #8 were dated 13/12/2026: "7 ventas el 13/12/2026 · Total vendido: Bs 154,60". Sale #4 was dated 11/12/2026, registered on 13/12/2026 at 14:50, Bs 75,00, with the note `QA31 fecha con año 0206 <b>ñandú</b> 'comillas' "dobles" 😀`.
  - No sales on 18/12 (today), 17/12, 16/12, 15/12, 14/12, 12/12, 10/12 or 01/12/2026.
- **Data I created:**
  - Products `TMV00094 QA35 Queso gramo` (Bs 0,042), `TMV00095 QA35 Clavo de olor gramo` (Bs 0,005; later changed to code `7790350000012`) and `TMV00096 QA35 Comino gramo` (Bs 0,125; later renamed `QA35 Comino gramo RENOMBRADO`, price Bs 0,900).
  - Sales #9, #10 and #13 to #18 on 18/12/2026; #11 and #12 on 17/12/2026; #19 on 30/11/2026.

## Summary

10 findings: **1 High, 4 Medium, 5 Low.**

- **F1 (High):** Outside this screen, on `/ventas/registrar`, a decimal quantity such as "0,5" kg silently becomes "05" (5 kg), and "1,5" becomes 15. The sales list then shows "15 × Zanahoria kg".
- **F2 (Medium):** After a product is renamed or its code changes, past sales in the list show the new name and code instead of what was sold.
- **F3 (Medium):** Each product line shows an amount with no unit price and no column header, so "250 × QA30 Arroz a granel gramo  Bs 10,00" reads like Bs 10,00 each. The rounding to Bs 0,10 cannot be seen.
- **F4 (Medium):** The chosen date is lost after a reload or after going to another screen and back. The list always returns to today.
- **F5 (Medium):** Once the day has sales, the screen has no way to reach "Registrar venta".

What worked well:
- "Total vendido" always matched the sum of the listed sales.
- Back-dated sales appear only under their sale date, and "Registrada" shows the real registration date and time.
- Sales registered at 22:0x local time appear under the local day, not the UTC day.
- Month boundaries work (30/11 vs 01/12).
- HTML and emoji in names and notes are shown as text.
- Double-clicking "Guardar venta" created one sale only.
- Changing the date quickly several times always ended on the last date.
- Future and empty dates get clear messages: "La fecha no puede ser posterior a hoy.", "Complete la fecha para ver sus ventas."

## Findings

### F1. Outside this screen, form at `/ventas/registrar`: a decimal quantity ("0,5" kg) is silently turned into an integer (05 = 5 kg)

- **Severity:** High
- **Origin:** own testing (found while creating sales for the list)
- **Relevant data:** product `Zanahoria kg` (`TMV00091`, Bs 5,00, stock 12). Other products are also sold by kg: `Papa kg`, `Tomate kg`, `Cebolla kg`.
- **Steps:**
  1. Open `/ventas/registrar`.
  2. In "Producto", type `TMV00091` and press Enter.
  3. In "Cantidad de Zanahoria kg", type `0,5`.
  4. Try again with `1,5` and `1.5`.
- **Expected:** The app accepts half a kilo (Bs 2,50). If decimals are not allowed, it shows a clear message, and the typed number is never changed into another one.
- **Actual:** The comma or dot is dropped with no message. `0,5` becomes "05" with "Subtotal" "Bs 25,00" and stock "12 → 7". `1,5` and `1.5` become "15" with "Bs 75,00" and stock "12 → -3". If saved, the sales list shows "15 × Zanahoria kg … Bs 75,00". "05" looks a lot like 0,5 at a glance, so a user typing fast can save 10 times the real quantity and charge 10 times the price. (I did not save the wrong quantity; I set it back to 1 for sale #17.)

### F2. Past sales show the product's current name and code, not those at the time of the sale

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** sale #13 (18/12/2026) included `3 × QA35 Comino gramo` (`TMV00096`) and `3 × QA35 Clavo de olor gramo` (`TMV00095`).
- **Steps:**
  1. Register sale #13 with these two products and open `/ventas`. The lines show "3 × QA35 Comino gramo / TMV00096 / Bs 0,40" and "3 × QA35 Clavo de olor gramo / TMV00095 / Bs 0,10".
  2. In `/productos`, edit `QA35 Comino gramo`: rename it to `QA35 Comino gramo RENOMBRADO` and change the price to `0,900`. Save.
  3. Edit `QA35 Clavo de olor gramo`: uncheck "Sin código de barras", set code `7790350000012` and save.
  4. Open `/ventas` again (date 18/12/2026).
- **Expected:** A recorded sale keeps the name and code the product had when it was sold, as a paper receipt would.
- **Actual:** Sale #13 now shows "3 × QA35 Comino gramo RENOMBRADO" and "3 × QA35 Clavo de olor gramo / 7790350000012". That name and that code did not exist when the sale was made. The amounts stayed historical ("Bs 0,40", "Bs 0,10"), which is correct. If the owners fix a product record and reuse it for a different item, every past sale of that record shows the wrong product.

### F3. Product line amounts have no unit price and no header, so they can be read as unit prices and the rounding is invisible

- **Severity:** Medium
- **Origin:** own testing, confirmed by `web research — totals must be checkable against the lines; rounding shown separately`
- **Relevant data:** sales #9, #10 and #13 on 18/12/2026. They include products sold by the gram with three-decimal prices: Bs 0,042, Bs 0,005, Bs 0,125 and Bs 0,04.
- **Steps:**
  1. Open `/ventas` with date 18/12/2026.
  2. Look at the "Productos" column of sales #9, #10 and #13.
- **Expected:** Each line clearly shows quantity × unit price = line amount, so the owner can check a sale. Any rounding is visible.
- **Actual:**
  - Each line shows "quantity × name" and then an amount with no label: "250 × QA30 Arroz a granel gramo … Bs 10,00", "1.000 × QA30 Azúcar gramo … Bs 10,00". Read left to right, it looks like 1.000 × Bs 10,00.
  - The amount sits right next to the "Pago" column, which makes it look like part of the payment, for example "Bs 15,00 Efectivo, pagó con Bs 100,00".
  - Line amounts are rounded to Bs 0,10 with no sign of it. "3 × QA35 Clavo de olor gramo … Bs 0,10" is really 3 × 0,005 = 0,015, and "333 × QA35 Queso gramo … Bs 14,00" is really 13,986. Without the unit price the owner cannot tell whether a line is right.

### F4. The chosen date is lost after a reload or after leaving the screen and coming back

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** sales #11 and #12 on 17/12/2026; today is 18/12/2026.
- **Steps:**
  1. Open `/ventas` and choose 17/12/2026 in "Fecha de la venta". The list shows "2 ventas el 17/12/2026".
  2. Reload the page (F5). Or go to `/ventas/registrar`, for example to add a forgotten sale for that day, and then press the browser's Back button.
- **Expected:** The list still shows 17/12/2026.
- **Actual:** The date goes back to today (18/12/2026) and the list shows today's sales. The URL stays `/ventas` and never includes the date. An owner reviewing yesterday's sales has to choose the date again every time, and may think the sale they just added is missing.

### F5. Once the day has sales, there is no way to go to "Registrar venta"

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** none on 18/12/2026 at the start, then sale #9 and later ones.
- **Steps:**
  1. Open `/ventas` on a day with no sales yet. The screen shows "Todavía no se registraron ventas hoy. Aquí aparecen las ventas del día con sus productos, su pago y su total." and a "Registrar venta" button.
  2. Register a sale and come back to `/ventas`.
- **Expected:** The "Registrar venta" button, or a menu, is always available.
- **Actual:** The button disappears as soon as the day has one sale. The page has no menu or link to any other screen, so the user must type `/ventas/registrar` in the address bar. That is a real obstacle for non-technical users.

### F6. The list does not refresh: a sale registered in another tab does not appear and the total is out of date

- **Severity:** Low
- **Origin:** own testing
- **Relevant data:** 7 sales on 18/12/2026, "Total vendido: Bs 78,20".
- **Steps:**
  1. Open `/ventas` (date 18/12/2026).
  2. In a second tab, register sale #18 (`1 × Huevo unidad`, Bs 1,00) for today.
  3. Go back to the first tab.
- **Expected:** The list updates, or there is a visible way to refresh it.
- **Actual:** It still shows "7 ventas el 18/12/2026 · Total vendido: Bs 78,20" without #18. Choosing the same date again does not reload it. Only a page reload shows "8 ventas … Bs 79,20". If the owner closes the day from this screen, the total can be out of date.

### F7. The day total is not split between cash and QR

- **Severity:** Low
- **Origin:** `web research — end-of-day report: sales total reconciled by payment type`
- **Relevant data:** 18/12/2026 has cash sales (#9, #13, #14, #15, #17, #18) and QR sales (#10, #16).
- **Steps:**
  1. Open `/ventas` with date 18/12/2026.
- **Expected:** When counting the cash drawer at the end of the day, the owner can see how much was cash and how much was QR.
- **Actual:** Only "Total vendido: Bs 79,20" is shown. To know the cash amount, the owner has to add up the "Efectivo" rows by hand.

### F8. The date field and the summary show dates in different formats

- **Severity:** Low
- **Origin:** own testing
- **Relevant data:** any date, for example 18/12/2026.
- **Steps:**
  1. Open `/ventas`.
  2. Compare the "Fecha de la venta" field with the summary line.
  3. Clear the year of the field.
- **Expected:** One date format everywhere: day/month/year.
- **Actual:** The field shows "12/18/2026" (month first) while the summary says "1 venta el 18/12/2026". With the year cleared, the field shows a mix of US order and Spanish placeholder: "12/17/aaaa". The field's format comes from the browser's language, so it may look right on the owners' laptop (see M2). In this browser, an owner could type 12/11 meaning 12 November and get 11 December.

### F9. Long names or notes squeeze the "Pago" column so the amount breaks across lines

- **Severity:** Low
- **Origin:** own testing
- **Relevant data:** on 18/12/2026, sale #10 includes the products with a 1,000-character name and with HTML in the name, and sale #13 has a 500-character note with no spaces.
- **Steps:**
  1. Open `/ventas` with date 18/12/2026 at 1366×768.
- **Expected:** "Pago" stays readable on every row.
- **Actual:** Other rows' long content squeezes the columns. On sale #17, which has normal data, "Efectivo, pagó con Bs 100,00" wraps into four lines, with "Bs" and "100,00" on separate lines. Sale #13's note becomes a column over 20 lines tall. The rows of 13/12/2026, which have no long texts, look fine.

### F10. After an invalid date, the previous day's result stays on screen

- **Severity:** Low
- **Origin:** own testing
- **Relevant data:** no sales on 15/12/2026; sales on 18/12/2026.
- **Steps:**
  1. Choose 15/12/2026. The screen shows "No hay ventas en la fecha elegida."
  2. Choose 19/12/2026, which is in the future.
  3. Repeat with 18/12/2026 followed by 19/12/2026.
- **Expected:** Only the error is shown, or the old result is clearly marked as belonging to another date.
- **Actual:** After step 2, the screen shows "La fecha no puede ser posterior a hoy." and below it still "No hay ventas en la fecha elegida.", although that date was never searched. In step 3 the full list of 18/12 stays visible under the error. It is labelled "8 ventas el 18/12/2026", which helps, but it is easy to misread. Clearing the field behaves the same way ("Complete la fecha para ver sus ventas." above the old list).

## Manual test cases

### M1. Sales around midnight, and the screen left open across midnight

- **Preconditions:** the store laptop with its real Windows time zone (Bolivia, UTC-4) and a test database. It must be possible to work at 23:50–00:10, or to move the Windows clock.
- **Steps:**
  1. At 23:55, open `/ventas`.
  2. At 23:58, register a sale for today in `/ventas/registrar`.
  3. At 00:02, register another sale.
  4. Without reloading, go back to the `/ventas` tab and look at the date and the list. Then reload.
  5. Choose the previous day and then the new day.
- **Expected:** The 23:58 sale appears only under the previous day and the 00:02 sale only under the new day. After the reload, the field shows the new day. Sales made between 20:00 and 23:59 local time (already the next day in UTC) never move to the next day. (I checked this at 22:03–22:09 and it worked.)

### M2. Date format on the owners' laptop

- **Preconditions:** the store's Windows laptop, Windows and browser in Spanish (Bolivia).
- **Steps:**
  1. Open `/ventas`.
  2. Look at the "Fecha de la venta" field.
  3. Type a date with the keyboard, for example 11 December.
  4. Clear the field.
- **Expected:** The field shows day/month/year (for example "18/12/2026"), the same as the summary "… el 18/12/2026". Typing 11/12/2026 shows the sales of 11 December.

### M3. Server stopped while using the list

- **Preconditions:** the list open with sales visible.
- **Steps:**
  1. Stop the server.
  2. Change the date.
  3. Reload the page.
  4. Start the server again and change the date again.
- **Expected:** A clear message in Spanish saying that the sales could not be loaded and what to do. The previous list is not presented as the sales of the new date, and "No hay ventas en la fecha elegida." is not shown as if the day had no sales. Once the server is back, the list loads normally.

### M4. Barcode scanner used while on the list screen

- **Preconditions:** USB barcode scanner connected and the list open.
- **Steps:**
  1. Scan a product barcode with no field selected.
  2. Click "Fecha de la venta" and scan again.
- **Expected:** The scan does not change the date to a strange value or break the page. At most, the date field shows a clear message, and choosing a date afterwards works normally.

### M5. A busy day with many sales

- **Preconditions:** a test database with 200–300 sales on one day, some with 10+ lines, realistic for a busy day.
- **Steps:**
  1. Open `/ventas` and choose that day.
  2. Scroll to the end.
  3. Change to another day and back.
- **Expected:** The list loads in a couple of seconds and scrolling is smooth. "N ventas" and "Total vendido" match the sum of all rows. The column headers remain understandable while scrolling.

### M6. Browser or laptop closed right after "Guardar venta"

- **Preconditions:** a sale with 3 products ready in `/ventas/registrar`.
- **Steps:**
  1. Click "Guardar venta" and immediately close the browser, or turn off the laptop.
  2. Reopen and open `/ventas` for that day.
  3. If the sale is missing, register it again.
- **Expected:** The sale appears complete (all 3 lines and the right total) or not at all, never with missing lines. After re-registering, it appears exactly once.

## Resolution

To be filled in by the developer after triage.

| Finding | Decision (fixed / ticket / discarded) | Ticket or reason |
| --- | --- | --- |
| F1 | discarded | Same as F2 of the #18 QA report (`MKA-18-stock-form.md`), F12 of the #23 one, F3 of the #25 one, F1 of the #26 one and F1 of the #31 one: quantities are whole units by decision (unit of measure postponed), products sold by weight are registered in whole grams, and the dropped comma is visible in the field, the subtotal and the stock before saving |
| F2 | discarded | Expected behavior, already considered when the list was built: editing a product corrects its data, so past sales showing the corrected name and code is right, and the amounts stay as charged. A different item is created as a new product, not by reusing one. Keeping a copy of the name and code in each sale is a data model change, like the price history that was postponed |
| F3 | discarded | Not for now. The unit price of a sale is not stored, only the quantity and the amount charged, so the current price would be wrong once it changes, and dividing the rounded amount does not give it back; storing it belongs to the postponed price history. The rounding to Bs 0,10 was decided in #31 (F10 of the #31 QA report) and is shown before saving. A future view with the details of a past sale could cover it |
| F4 | discarded | Same as F10 of the #23 QA report (`MKA-23-inventory-movements-list.md`), F8 of the #11 one and F5 of the #25 one: keeping the chosen date in the address is out of this ticket's scope, and choosing it again takes seconds |
| F5 | ticket | [#20 Add a navigation menu](https://github.com/javier0097/MarketApp/issues/20): the menu links every screen, so "Registrar venta" can always be reached from the list. Same as F4 of the #23 QA report (`MKA-23-inventory-movements-list.md`) |
| F6 | discarded | Same as F3 of the #23 QA report (`MKA-23-inventory-movements-list.md`) and F3 of the #26 one: real-time updates are not needed, one person records sales at a time, and the list loads again when it is opened, reloaded or reached with the back button |
| F7 | ticket | [#38 Show the total sold by payment method](https://github.com/javier0097/MarketApp/issues/38) |
| F8 | discarded | Same as F2 of the #23 QA report (`MKA-23-inventory-movements-list.md`): the date field is the browser's native one, and its day/month order follows the browser's language, which the page cannot change. M2 checks it on the store laptop |
| F9 | discarded | It was caused by data that can no longer be entered (product names far over the 200-character limit, created before it) and a 500-character note without spaces. With real data it would happen rarely, and the wrapped payment is still readable |
| F10 | discarded | Same as F7 of the #23 QA report (`MKA-23-inventory-movements-list.md`): chosen on purpose, the list keeps the last valid date while the field is empty or invalid, the error shows next to the field, and the summary says which date the sales belong to |

## Manual test results

To be filled in by the developer after running the manual test cases.

| Case | Result (passed / failed / not run) | Decision (fixed / ticket / discarded) | Notes, ticket or reason |
| --- | --- | --- | --- |
| M1 | passed | | Simulated in a test database and by moving the browser clock. A sale registered at 23:58 appears only under its sale date and one at 00:02 only under the next one, both with only the time in "Registrada". Left open past midnight, the field keeps the previous day until reloaded, and the new day can be chosen and shows the "hoy" message. The reload itself was not simulated: the screen takes today from the device clock when it opens |
| M2 | not run | | The store laptop was not available. Same check as M2 of the #23 QA report (`MKA-23-inventory-movements-list.md`) and M6 of the #31 one, still pending: on the laptop the field should show `dd/mm/aaaa`, which F8's discard relies on |
| M3 | passed | | Simulated by stopping and starting a test server. With it stopped, changing the date shows "No se pudo conectar con el sistema. Verifique que el servidor esté iniciado." instead of any list, and reloading shows the browser's own error page, as accepted in M4 of the #11 QA report (`MKA-11-product-list.md`). Once it is back, choosing another date loads normally. Choosing the date that failed again does not retry: another date must be chosen first, or the page reloaded |
| M4 | not run | discarded | The screen only reads data and has no field selected when it opens, so a scan does nothing. A scan into the date field can only change the date shown: a future one shows the error next to the field and keeps the last result (F10), and a past one shows that date's sales with the date in the summary. Choosing the date again fixes it |
| M5 | not run | discarded | As M6 of the #23 QA report (`MKA-23-inventory-movements-list.md`) and M6 of the #11 one, large volumes are out of scope for now. The list loads only one day, so its size does not grow with the history, and a few hundred sales are a small query. Headers that stay visible while scrolling were discarded in F9 of the #11 QA report |
| M6 | not run | discarded | Not related to this ticket: saving a sale did not change, and it already passed as M5 of the #31 QA report (`MKA-31-sale-form.md`), where closing the browser and killing the server never left a sale incomplete. The list only shows what was saved |
