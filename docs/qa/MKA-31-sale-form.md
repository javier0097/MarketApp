# QA report: Registrar venta

- **Date:** 2026-12-13
- **URL:** `http://localhost:5130/ventas/registrar`. Results were checked in `http://localhost:5130/inventario/movimientos` and `http://localhost:5130/productos`.
- **Data that already existed:** 107 products, many left by earlier QA sessions, and no movements dated today. The first sale saved was #1.
- **Data left by this session:** sales #1 to #8 (12 movements). "Papa kg" ended with stock -3 and "Queso criollo" with -1. The price of "Sal Cumbre 1kg" was changed to Bs 12,00 for F2 and then set back to Bs 2,50.

## Summary

16 findings: 6 High, 9 Medium, 1 Low.

High:

- **F1:** a quantity typed as `1,5` becomes `15` with no message, and is saved.
- **F2:** if a price changes while the sale is open, the change shown before saving is not the change that is saved.
- **F3:** Tab and Enter after scanning empties the whole sale, with no confirmation.
- **F4:** a code that is not found stays in the field and joins the next scan, so that product is not added either.
- **F5:** removing the last product keeps "Pago por QR" and the note, hidden, for the next sale.
- **F6:** going back or reopening the page loses the sale with no warning.

What worked well:

- The normal sale, the same product scanned twice (adds 1), and search without accents.
- Double click and double Enter on "Guardar venta" saved only one sale.
- The stock of the 7 products checked at the end matched the sales.
- The empty, future and too old date messages, and the empty, 0 and too large quantity messages, are clear.
- A past date stays for the next sale, but the screen says so in bold: "Fecha de la venta: viernes, 11 de diciembre de 2026 (no es hoy)".

The web research covered cash register sales, scanner input and money fields. The scenarios it added (exact payment, change recalculated after removing a product, pasting `Bs 1.250,50`, leading zeros in the quantity) all worked, so no finding comes from it.

## Findings

### F1. A decimal quantity loses its comma and becomes ten times larger

- **Severity:** High
- **Origin:** own testing
- **Relevant data:** "Papa kg" (TMV00006), Bs 4,00, stock 12
- **Steps:**
  1. In "Producto", enter `TMV00006` and press Enter.
  2. Press Tab twice to reach "Cantidad" and type `1,5`.
  3. Go to "Guardar venta" with Tab and press Enter.
- **Expected:** 1,5 is accepted, or a message says that only whole numbers are allowed.
- **Actual:** the comma is ignored and the field shows `15`. Sale #6 was saved with "Total: Bs 60,00", and the stock went from 12 to -3. There is no message. The store has products named "kg" (Papa, Tomate, Cebolla, Zanahoria), so typing 1,5 is natural.
- **Variations:**
  - `1.5` also loses its point.
  - `-3` becomes `3`.
  - Clicking on "Cantidad" does not select the number already there: with a 2 in the field, clicking and typing `1.5` gave `215`.

### F2. If a price changes while the sale is open, the change shown is wrong

- **Severity:** High
- **Origin:** own testing
- **Relevant data:** "Sal Cumbre 1kg" (TMV00089), Bs 2,50 when it was added to the sale
- **Steps:**
  1. Add `TMV00089` to the sale and type `10` in "Pagó con".
  2. In another tab, edit the product, set the price to Bs 12,00 and save.
  3. Go back to the sale and click "Guardar venta".
  4. Change "Pagó con" to `20` and click "Guardar venta" again.
- **Expected:** the sale is saved with the amounts on the screen, or the screen updates the price and says that it changed.
- **Actual:**
  - In step 3 the screen contradicts itself. It shows "Total: Bs 2,50" and "Cambio: Bs 7,50" together with "El monto pagado no cubre el total. Faltan Bs 2,00."
  - In step 4 the screen shows "Cambio: Bs 17,50", but the sale is saved as "Total: Bs 12,00 · Cambio: Bs 8,00". A user who hands over the change before saving loses Bs 9,50.
  - Nothing says that the price changed.

### F3. Tab and Enter after scanning empties the whole sale

- **Severity:** High
- **Origin:** own testing
- **Relevant data:** a sale with "Huevo unidad" and "Fideo Lazzaroni 400g"
- **Steps:**
  1. Scan two products. The cursor stays in "Producto".
  2. Press Tab, then Enter.
- **Expected:** Tab goes towards the quantity or the payment, or emptying the sale asks for confirmation.
- **Actual:** the first Tab lands on "Vaciar venta", and Enter removes all the products at once. There is no confirmation and no way to undo it. In a long sale everything has to be scanned again. One click on "Vaciar venta" does the same.

### F4. A code that is not found joins the next scan

- **Severity:** High
- **Origin:** own testing
- **Relevant data:** `9999999999999` does not exist; `7772106000071` is "Fideo Lazzaroni 400g"
- **Steps:**
  1. In "Producto", type `9999999999999` and press Enter, as the scanner does.
  2. Without touching anything, type `7772106000071` and press Enter.
- **Expected:** the second product is added. The first code is reported as not found.
- **Actual:** the first code stays in the field and the second is added to it: "Ningún producto coincide con «99999999999997772106000071».". The second product exists but is not added. From then on every scan fails until the user clears the field, and someone scanning without looking at the screen will miss those products.

### F5. Removing the last product keeps the payment and the note for the next sale

- **Severity:** High
- **Origin:** own testing
- **Relevant data:** "Huevo unidad" (TMV00003) and "Cebolla kg" (TMV00004)
- **Steps:**
  1. Add `TMV00003`, check "Pago por QR" and write a note.
  2. Click "Quitar". The screen looks like a new sale, and the payment and the note are no longer visible.
  3. Add `TMV00004` for the next customer and click "Guardar venta".
- **Expected:** the new sale starts as cash and without a note, as it does after "Vaciar venta".
- **Actual:** "Pago por QR" was still checked, and sale #7 was saved as "1 producto · Pago por QR". The previous note also comes back: in another attempt, the note and its error message reappeared when a new product was added.

### F6. Leaving the page loses the sale with no warning

- **Severity:** High
- **Origin:** own testing
- **Relevant data:** a sale with "Huevo unidad"
- **Steps:**
  1. Open `/productos`, then `/ventas/registrar`, and add a product.
  2. Press the browser's back button, or open the address of the screen again.
  3. Return to the sale.
- **Expected:** a warning before leaving, or the sale is still there.
- **Actual:** the page changes with no warning, and the sale is empty on return. The F5 key could not be tested with the tool; see M4.

### F7. The sale is saved while a code is still unresolved in "Producto"

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** "Huevo unidad" in the sale; `9999999999999` does not exist
- **Steps:**
  1. Add `TMV00003`.
  2. Type `9999999999999` and press Enter. "Ningún producto coincide con «9999999999999»." appears.
  3. Click "Guardar venta".
- **Expected:** a warning that the last code was not added.
- **Actual:** sale #8 is saved without that product, and the message disappears. The code stays in "Producto" for the next sale, whose first scan will fail as in F4.

### F8. An incomplete code adds the first product that matches

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** several products have codes that start with `77721060000`
- **Steps:**
  1. In "Producto", type `77721060000` (two digits missing) and press Enter.
- **Expected:** with several matches and no exact code, the user has to choose.
- **Actual:** the product with code 7772106000095 is added at once, with no message. The same happens with names: typing `leche` quickly and pressing Enter adds the first of three products called "Leche PIL entera 1L". The user can only notice by reading the list.

### F9. Scanning with the cursor in another field changes the quantity or the payment

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** "Café Copacabana 250g" with quantity 1; code `7772106000026`
- **Steps:**
  1. Add `TMV00008` and leave the cursor in "Cantidad", as after correcting it.
  2. Type `7772106000026` and press Enter, as the scanner does.
- **Expected:** Enter in "Cantidad" returns to "Producto", so that the next scan adds a product.
- **Actual:**
  - Enter does nothing and the code is written in the quantity. The total goes up to "Bs 4.443.026.500,00", the scanned product is not added and the previous quantity is lost.
  - Saving is blocked with "La cantidad debe estar entre 1 y 99.999.". The field is narrow and shows only part of the number, so it is hard to see what happened.
  - In "Pagó con" the same code becomes 777210,00. Saving is blocked there too.

### F10. The subtotal is rounded to 10 centavos with no explanation

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** products whose price does not end in 0 centavos
- **Steps:**
  1. Add `TMV00086` (Bs 46,75), `7772106000057` (Bs 1,23) and `TMV00092` (Bs 0,042), with quantity 1.
- **Expected:** price by quantity, or a text saying that amounts are rounded.
- **Actual:** the user sees a multiplication that does not add up, and nothing on the screen explains it. If the rounding is intended, it should say so.

| Unit price | Quantity | Subtotal shown |
| --- | --- | --- |
| Bs 46,75 | 1 | Bs 46,80 |
| Bs 1,23 | 1 | Bs 1,20 |
| Bs 9.999,99 | 1 | Bs 10.000,00 |
| Bs 0,042 | 1 | Bs 0,10 |
| Bs 0,042 | 155 | Bs 6,50 (exact: 6,51) |

### F11. Selling more than the stock is only marked in red

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** "Queso criollo" (TMV00002), stock 0
- **Steps:**
  1. Add `TMV00002` and click "Guardar venta".
- **Expected:** the sale may be allowed, but a text says that there is not enough stock.
- **Actual:** the only sign is "0 → -1" in red. The sale is saved and the confirmation does not mention it. `/productos` then shows stock -1. This also hides mistakes such as the one in F1.

### F12. The note and the sale number cannot be seen after saving

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** sale #4, saved with a note that starts with "QA31 fecha con año 0206"
- **Steps:**
  1. Save a sale with a note.
  2. Open `/inventario/movimientos`.
- **Expected:** the note appears in the "Nota" column, or it is clear where to find it.
- **Actual:** the "Nota" column is empty for that sale, and the confirmation does not show the note either. The movements do not show the sale number or the payment method. I did not find a way to see them in the screens I was given.

### F13. Typing `1.000` in "Pagó con" becomes 1,00

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** a sale with a total of Bs 19,90
- **Steps:**
  1. In "Pagó con", type `1.000` key by key.
- **Expected:** one thousand, as the app itself writes it ("Bs 1.234,50").
- **Actual:** the field shows `1,00` and the screen says "Faltan Bs 18,90". Typing `1.250` gives `1,25`. Pasting `Bs 1.250,50` does work, so typing and pasting behave differently.

### F14. Products with the same name cannot be told apart in the search

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** three products called "Leche PIL entera 1L" (TMV00090 and 7772106000040 at Bs 9,00; 7772106000019 at Bs 7,50)
- **Steps:**
  1. In "Producto", type `leche`.
- **Expected:** the list shows the price, and maybe the stock, to help choose.
- **Actual:** the three options show the same name and only the code changes. It is easy to charge the wrong price. The code of the highlighted option is grey on dark green and hard to read.

### F15. Paying and saving with the keyboard is slow

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** a sale with three products
- **Steps:**
  1. Scan three products and try to reach "Pagó con" with Tab.
  2. Type the amount and press Enter.
- **Expected:** a short way from "Producto" to the payment, and Enter saves or moves on.
- **Actual:** Tab goes through "Vaciar venta" and then "Cantidad" and "Quitar" for each product, so three products need 8 Tabs. Enter in "Cantidad", "Pagó con" and "Nota" does nothing and gives no hint.

### F16. With an invalid amount, the screen repeats or contradicts itself

- **Severity:** Low
- **Origin:** own testing
- **Relevant data:** one sale of Bs 25,00 and another of Bs 7,00
- **Steps:**
  1. With a total of Bs 25,00, type `20` in "Pagó con" and save.
  2. With a total of Bs 7,00, type `777210` and save.
- **Expected:** one message, and no change calculated from an amount that is not accepted.
- **Actual:**
  - In step 1 the missing amount appears twice: "El monto pagado no cubre el total. Faltan Bs 5,00." and "Faltan Bs 5,00".
  - In step 2, "El monto pagado debe estar entre Bs 0,01 y Bs 99.999,99." appears together with "Cambio: Bs 777.203,00".

## Manual test cases

### M1. Fast scanning with the real scanner

- **Preconditions:** USB scanner connected; 10 products with a barcode and stock.
- **Steps:**
  1. Open "Registrar venta" and scan the 10 products as fast as possible.
  2. Scan one of them 5 times in a row.
- **Expected:** all the products are in the list with the right quantities. No codes are joined or cut, and the cursor stays in "Producto".

### M2. Scanning a product that is not registered, in the middle of a sale

- **Preconditions:** USB scanner connected; one item whose barcode is not in MarketApp.
- **Steps:**
  1. Scan a registered product, then the unregistered one, then another registered product.
- **Expected:** both registered products are added, and it is clear which code was not found. Today F4 is expected to appear.

### M3. The server stops while saving

- **Preconditions:** a sale with several products, a payment and a note.
- **Steps:**
  1. Stop the server and click "Guardar venta".
  2. Start the server and click "Guardar venta" again.
  3. Check `/inventario/movimientos` and the stock.
- **Expected:** a clear message in Spanish, with nothing on the screen lost. After the retry there is exactly one sale and the stock goes down only once.

### M4. Reloading or closing the browser in the middle of a sale

- **Preconditions:** a sale with several products, not saved.
- **Steps:**
  1. Press F5 and look at the sale.
  2. Build the sale again, close the browser and reopen it.
- **Expected:** a warning before losing the sale, or the sale is still there.

### M5. The laptop sleeps or shuts down in the middle of a sale

- **Preconditions:** a sale with several products, not saved.
- **Steps:**
  1. Close the laptop lid for a few minutes, open it and save the sale.
  2. Start another sale, turn off the laptop without saving and turn it on again.
- **Expected:** after sleeping, the sale is saved once with the right date. After shutting down there is no half-saved sale and the stock has not changed.

### M6. The date format on the store's laptop

- **Preconditions:** the store's laptop and its usual browser, in Spanish.
- **Steps:**
  1. Open "Registrar venta" and look at "Fecha".
- **Expected:** day/month/year. In the test browser it appeared as month/day/year (`12/13/2026`, and `mm/dd/aaaa` when empty). This may depend only on the browser's language.

### M7. The screen stays open past midnight

- **Preconditions:** "Registrar venta" open before midnight, with today's date.
- **Steps:**
  1. After midnight, without reloading, add a product and look at "Fecha".
  2. Save the sale.
- **Expected:** the date is the new day, or the screen warns that it is not today.

## Resolution

To be filled in by the developer after triage.

| Finding | Decision (fixed / ticket / discarded) | Ticket or reason |
| --- | --- | --- |
| F1 | discarded | Same as F2 of the #18 QA report (`MKA-18-stock-form.md`), F3 of the #25 one and F1 of the #26 one: quantities are whole units by decision (unit of measure postponed), and the dropped comma, point or minus sign is visible in the field, the subtotal and the total before saving. Clicking on the field without selecting its number also stays as it is, for the same reason: the result is visible |
| F2 | discarded | It needs a price changed in another tab while the sale screen stays open, and the owners do not usually work that way. The products load again when the screen is opened and after each sale |
| F3 | ticket | [#33 Ask for confirmation before emptying a sale](https://github.com/javier0097/MarketApp/issues/33) |
| F4 | discarded | Same as F6 of the #23 QA report (`MKA-23-inventory-movements-list.md`): the joined code shows in the field and in the message, so the user sees the problem, and clearing the field is easy. Clearing it automatically would let the code that failed go unnoticed |
| F5 | fixed | Removing the last product now leaves the screen as a new sale, like "Vaciar venta": the payment and the note are cleared, and the date stays |
| F6 | ticket | [#34 Do not lose a sale in progress when leaving the page](https://github.com/javier0097/MarketApp/issues/34) |
| F7 | discarded | A code that matches no product is not registered, so it does not belong in the sale. If it stays in the field for the next sale, it is the same case as F4: it is visible and easy to clear |
| F8 | discarded | Enter picks the first result, which is highlighted before pressing it, and is the quick way to choose with the keyboard. The added product shows in the sale with its name, code and price, and can be removed with one click. Scanning is not affected: a complete code is added without Enter |
| F9 | discarded | It does not go unnoticed: the quantity and the total become huge, and the sale is rejected because the quantity is above the maximum, so nothing wrong is saved. It is easy to correct |
| F10 | discarded | Decided in the ticket: each subtotal is rounded to Bs 0,10, the smallest coin in use, and the result is visible before saving |
| F11 | discarded | By decision a sale can leave the stock negative: the product is already in the customer's hands, so what is wrong is the recorded stock. The screen shows it in red and does not block it |
| F12 | ticket | [#35 List sales](https://github.com/javier0097/MarketApp/issues/35) |
| F13 | discarded | Same as F1 of the #4 QA report (`MKA-4-product-form.md`), F3 of the #18 one, F2 of the #25 one and F3 of the #30 one: the owners do not usually write a thousands separator, and the field shows the value that stays. Here the missing amount also shows in red, and an amount below the total cannot be saved |
| F14 | discarded | The chosen product is checked in the sale itself, which shows its name, code and unit price, and a wrong one can be removed with one click. Products registered twice with the same name are covered by #12 |
| F15 | discarded | The payment is one click away and "Pagó con" is optional. Enter not saving is also safer: if the scanner is set to send Enter one day, it could save a sale halfway through |
| F16 | fixed | When the payment does not cover the total, only "Faltan" shows the amount, in red, and "Pagó con" keeps the red border without its message. When the amount is out of range, the message stays and "Cambio" is hidden. The error is also cleared when the products or their quantities change, because it depends on the total |

## Manual test results

To be filled in by the developer after running the manual test cases.

| Case | Result (passed / failed / not run) | Decision (fixed / ticket / discarded) | Notes, ticket or reason |
| --- | --- | --- | --- |
| M1 | passed | | Simulated in the browser, without the physical scanner: 10 barcodes sent character by character with about a millisecond between them and no Enter, as the store's scanner does, then one of them 5 more times. Every product was in the list with the right quantity, nothing was joined or cut, and the cursor stayed in "Producto" |
| M2 | failed | discarded | Simulated as M1. The first product was added, but the code that is not registered stayed in the field and the next one joined it, so that product was not added. It is F4, discarded: the message shows the joined code and clearing the field is easy |
| M3 | passed | | Simulated with a test server and database. With the server stopped, saving showed "No se pudo conectar con el sistema. Verifique que el servidor esté iniciado." and kept the products, the payment and the note, and nothing was recorded. After starting it again, the second save recorded one sale and the stock went down once |
| M4 | failed | ticket | Reloading the page loses the sale with no warning. It is F6: [#34 Do not lose a sale in progress when leaving the page](https://github.com/javier0097/MarketApp/issues/34) |
| M5 | passed | | Simulated against a test database; the laptop was not put to sleep. Browser closed: five sales whose connection was dropped right after sending them were recorded in full. Shutdown: the server process was killed at a random moment during a series of sales, five times. No sale was left without some of its products, the stock matched the movements and SQLite's integrity check passed. Twice the last sale was recorded but the server was killed before answering: saving it again after that would record it twice, which needs the server to stop in the few milliseconds between the two |
| M6 | not run | | The store laptop was not available. Same check as M2 of the #23 QA report (`MKA-23-inventory-movements-list.md`) and M5 of the #25 one, still pending: on the laptop the field should show `dd/mm/aaaa` |
| M7 | passed | | Simulated by moving the browser clock one day forward with the screen open. "Fecha" keeps the previous day, but as soon as a product is added the screen shows "Fecha de la venta: domingo, 13 de diciembre de 2026 (no es hoy)" in bold. The date also stays after saving, so the following sales keep the previous day, with the same warning, until it is changed or the page is reloaded |
