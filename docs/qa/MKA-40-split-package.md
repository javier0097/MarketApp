# QA report: Fraccionar paquete

- **Date:** 2026-12-25
- **URL:** http://localhost:5130/inventario/fraccionar
- **Data that already existed:** 110 products, many from earlier QA sessions, some with negative stock (for example "QA35 Queso gramo", -666). No movements registered that day. Two products share the name "QA30 Pan suelto" (TMV00092 and TMV00093).
- **Data created for this session:**

| Product | Code | Sale price | Stock loaded |
| --- | --- | --- | --- |
| QA40 Cigarros LM cajetilla 20 | 7790400000016 | Bs 18,00 | 50 for Bs 750,00 |
| QA40 Cigarro LM suelto | TMV00097 | Bs 1,00 | none |
| QA40 Chicle caja 100 | 7790400000023 | Bs 20,00 | 3 for Bs 50,00, then 1 for Bs 30,00 (later edited to Bs 18,00) |
| QA40 Chicle unidad | 7790400000030 | Bs 0,30 | none |

The test splits are still in the QA database, including the wrong ones described below.

## Summary

12 findings: 2 High, 8 Medium, 2 Low.

- **F1 (High):** a package with no known cost is split at Bs 0,00 without any warning.
- **F2 (High):** the quantity fields silently drop letters, commas and signs. A product code read into "Unidades por paquete" was saved as 97 units.
- **F3 (Medium):** pasting `2.000` leaves `2`.
- **F4 (Medium):** a wrong split cannot be edited or undone from the movements list.
- **F5 (Medium):** more packages than the stock can be opened, with only red text as a warning.
- **F6 (Medium):** after an unknown code, the next scan is added to the old text.
- **F7 (Medium):** the dropdown covers the message that explains the error.
- **F8 (Medium):** a package cannot hold more than 10.000 units, which rules out large sacks sold by the gram.
- **F9 (Medium):** scanning the package shows errors on untouched fields and skips "Cantidad de paquetes".
- **F10 (Medium):** the cost used is never shown, and stays wrong after the stock entry is corrected.

What worked:

- The normal task, by scanner-style typing and by name. The form clears and the cursor returns to the first field after saving.
- Each split leaves one "Salida por fraccionamiento" and one "Ingreso por fraccionamiento", and stock always matched the movements.
- Double Enter and double click on "Guardar fraccionamiento" saved only once.
- Empty fields, zero, 1.001 packages and a 13-digit barcode in "Unidades por paquete" were rejected.
- An exact code wins over a longer code that contains it (036000291452 and 0036000291452).
- Reloading halfway leaves an empty form and saves nothing.

## Findings

### F1. A package with no known cost is split at Bs 0,00 without warning

- **Severity:** High
- **Origin:** `own testing`
- **Relevant data:** "Pañuelos UPC" (036000291452), stock 0. "QA30 Pan suelto" (TMV00092), stock 847.
- **Steps:**
  1. In "Paquete que abre", enter `036000291452` and press Enter.
  2. In "Producto suelto", choose "QA30 Pan suelto" (TMV00092).
  3. In "Unidades por paquete", enter `10` and press Enter.
  4. Open `/inventario/movimientos`.
  5. Open `/inventario/ingresar` and choose TMV00092.
- **Expected:** a warning that the package has no cost, before saving.
- **Actual:** "Fraccionamiento guardado", with no mention of cost. Both movements have "Monto total" Bs 0,00 and the units have "Costo unitario" Bs 0,00. The zero then spreads: "Ingresar stock" shows "Costo unitario anterior (25/12/2026): Bs 0,00" for the loose product.

### F2. The quantity fields silently drop letters, commas and signs, and save a different number

- **Severity:** High
- **Origin:** `own testing`
- **Relevant data:** package 7790400000016, loose product TMV00097.
- **Steps:**
  1. Enter `7790400000016` in "Paquete que abre" and press Enter.
  2. Enter `TMV00097` in "Producto suelto" and press Enter. The cursor moves to "Unidades por paquete".
  3. Enter `TMV00097` again and press Enter, as in a double read or a repeated entry.
- **Expected:** a message that the value is not a valid quantity, and nothing saved.
- **Actual:** the letters are dropped, 97 is left, and Enter saves it: "QA40 Cigarro LM suelto · Ingreso: 97". The pack holds 20. The summary did show the number, but there is no time to read it when Enter follows immediately.
- **Other values with the same cause (not saved):**
  - `1,5` becomes `15`, in both quantity fields.
  - `-2` becomes `2`, and `-20` becomes `20`.

### F3. Pasting a number with a thousands separator leaves only the first digits

- **Severity:** Medium. It is less common than typing, but the number is wrong and is accepted.
- **Origin:** `own testing`
- **Relevant data:** none. The app itself writes thousands this way, for example stock "1.220".
- **Steps:**
  1. Copy the text `2.000`.
  2. Paste it into "Unidades por paquete" with Ctrl+V.
- **Expected:** 2000, the same as when it is typed.
- **Actual:** the field shows `2`, a valid value. Typing `2.000` key by key gives `2000`.
- **Related:** entering `99999999999999999999` in one go over `46000` is ignored without a message, and `46000` stays in the field.

### F4. A wrong split cannot be corrected

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** the 97-unit split from F2.
- **Steps:**
  1. Save a split with a wrong number of units.
  2. Open `/inventario/movimientos` and look for a way to correct it.
- **Expected:** a way to edit or undo the split, or a text that says how to correct it.
- **Actual:** "Ingreso" rows have an "Editar" button, but the two split rows have none. I found no other way on the screens I used. The reverse split is not possible either, because "Unidades por paquete" must be at least 2.

### F5. More packages than the stock can be opened, with only red text as a warning

- **Severity:** Medium. Other products already have negative stock, so allowing it may be intentional. The problem is how weak the warning is.
- **Origin:** `own testing`
- **Relevant data:** "QA40 Cigarros LM cajetilla 20" with stock 49.
- **Steps:**
  1. Choose package 7790400000016 and loose product TMV00097.
  2. Enter `60` in "Cantidad de paquetes" and `20` in "Unidades por paquete".
  3. Press "Guardar fraccionamiento".
- **Expected:** a message in words that there are only 49 packages, before saving.
- **Actual:** the summary shows "Stock: 49 → -11" in red, without any text. It saves, and "Fraccionamiento guardado" does not mention the negative stock. The loose product gained 1.200 units.

### F6. After an error, the next scan is added to the old text

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** 7790400000047 is not a registered code.
- **Steps:**
  1. Scan `7790400000047` in "Paquete que abre" (code plus Enter). The error appears and the cursor stays in the field.
  2. Scan another code without touching anything.
- **Expected:** the new code replaces the rejected one.
- **Actual:** the new code is added at the end, so it fails too. In "Producto suelto", after the error in F12, this gave: "«7790400000016TMV00097» no es el nombre ni el código de ningún producto." The user has to clear the field by hand.

### F7. The dropdown covers the message that explains the error

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** 7790400000047 is not a registered code.
- **Steps:**
  1. Enter `7790400000047` in "Paquete que abre" and press Enter.
- **Expected:** the whole error message can be read.
- **Actual:** the box "Ningún producto coincide con «7790400000047»." covers it. The hidden message is the useful one: "«7790400000047» no es el nombre ni el código de ningún producto. Elija uno en la lista que aparece al escribir o escanee el código de barras del producto." Neither text says that the product may need to be created first.

### F8. Large sacks sold by the gram cannot be split

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** "QA30 Arroz a granel gramo" (7790300000000), sold by the gram.
- **Steps:**
  1. Choose any package, and "QA30 Arroz a granel gramo" as the loose product.
  2. Enter `46000` in "Unidades por paquete" (a 46 kg sack) and press Enter.
- **Expected:** the split is accepted, since the store sells products by the gram.
- **Actual:** "Las unidades por paquete deben estar entre 2 y 10.000." Any package over 10 kg is ruled out.

### F9. Scanning the package shows errors on untouched fields and skips "Cantidad de paquetes"

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** any registered package.
- **Steps:**
  1. Open the screen and scan `7790400000016` (code plus Enter).
- **Expected:** the product is chosen, the cursor moves to the next field, and there are no errors yet.
- **Actual:**
  - Two red errors appear on every split: "Falta el producto suelto. Búsquelo por nombre o código, o escanee su código de barras." and "Ingrese cuántas unidades trae cada paquete."
  - The cursor jumps to "Producto suelto". To open more than one package, the user has to go back.
- **Note:** "Ingresar stock" shows the same early errors after a scan.

### F10. The cost used is never shown, and stays wrong after the stock entry is corrected

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** "QA40 Chicle caja 100" with 3 boxes at Bs 16,667 and 1 box at Bs 30,00.
- **Steps:**
  1. Split 1 box into 100 units of "QA40 Chicle unidad".
  2. In `/inventario/movimientos`, edit the Bs 30,00 entry and change "Costo total" to `18`.
  3. Look at the movements of the split.
- **Expected:** the summary shows the cost the units will get. After the correction, the split is updated or the user is told that it was not.
- **Actual:** the split used Bs 30,00, the cost of the latest entry, and "Resumen" never showed it. After the correction, the split still has Bs 30,00 and Bs 0,30 per unit, with no notice. F4 means it cannot be fixed by hand.

### F11. Typing the full product name and pressing Tab does not choose the product

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** "QA40 Chicle caja 100", whose name is unique.
- **Steps:**
  1. Type `qa40 chicle caja 100` in "Paquete que abre" and press Tab.
  2. Fill in the other fields and press Enter.
- **Expected:** the only match is chosen, as happens with a full code plus Tab.
- **Actual:** nothing is chosen and nothing says so until saving: "Elija el producto en la lista que aparece al escribir «qa40 chicle caja 100»."

### F12. Choosing the same product twice is only reported on saving

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** "QA40 Cigarros LM cajetilla 20" with stock 49.
- **Steps:**
  1. Enter `7790400000016` in "Paquete que abre" and in "Producto suelto".
  2. Enter `20` in "Unidades por paquete" and press Enter.
- **Expected:** the error appears when the second product is chosen, and there is no summary.
- **Actual:** the product is accepted as "Elegido". The error "El producto suelto debe ser distinto del paquete." only appears on saving. Meanwhile, the summary shows two contradictory results for the same product: "Stock: 49 → 48" and "Stock: 49 → 69".

## Scenarios from the web research

None of these produced a new finding.

| Scenario | Source | Result |
| --- | --- | --- |
| The total cost is kept when a case becomes units | [Houseblend, case to each conversion](https://www.houseblend.io/articles/netsuite-units-of-measure-case-to-each-conversion) | Passed. Bs 18,00 into 7 units kept Bs 18,00 in total, Bs 2,571 per unit |
| Values at the edge of the allowed range | [Shopify, number field](https://shopify.dev/docs/api/pos-ui-extensions/2026-07-rc/web-components/forms/number-field.md) | Passed. 10.000 units accepted; 46.000 units and 1.001 packages rejected |
| Stock pushed below zero | [OpenLMIS, inventory fields](https://openlmis.atlassian.net/wiki/spaces/OP/pages/92504228/1125+Product+grid+auto-calculates+inventory+fields) | Already covered by F5 |
| The scanner sends Enter twice | [Cleverence, Enter after scan](https://www.cleverence.com/amp/articles/for-business/ls2208-enter-after-scan-5829/) | Only double Enter on saving was tested, and it passed. See M1 for the real scanner |

I also tried leading zeros (`007` is taken as 7) and a code with spaces around it. Both worked.

## Manual test cases

### M1. The real scanner completes a split

- **Preconditions:** a package and a loose product, both with printed barcodes, and stock of the package.
- **Steps:**
  1. Open the screen and scan the package.
  2. Scan the loose product as soon as possible.
  3. Type the units and press Enter.
  4. Repeat 10 times in a row, without looking at the screen between scans.
- **Expected:** each code lands whole in its own field, and there are 10 correct splits. In a simulation with no pause at all between the two codes, part of the second one ended up in "Paquete que abre".

### M2. The same product is scanned twice by accident

- **Preconditions:** same as M1. If internal codes (TMV…) are printed as labels, also use a loose product with one of them.
- **Steps:**
  1. Scan the package.
  2. Scan the loose product twice in a row.
- **Expected:** nothing is saved and the user sees what happened. With an internal code, F2 predicts a wrong save.

### M3. The server stops before saving

- **Preconditions:** the form is complete and valid. Write down the stock of both products.
- **Steps:**
  1. Stop the server.
  2. Press "Guardar fraccionamiento".
  3. Start the server again and press the button once more.
- **Expected:** a clear message in Spanish that it was not saved, the data still in the form, and a single split after the retry.

### M4. The server or the laptop stops while saving

- **Preconditions:** the form is complete and valid. Write down the stock of both products.
- **Steps:**
  1. Press "Guardar fraccionamiento" and stop the server, or turn off the laptop, at that moment.
  2. Start again and check `/inventario/movimientos` and `/productos`.
- **Expected:** both movements exist or neither does. There is never an exit without its entry.

### M5. The browser is closed halfway

- **Preconditions:** the form is partly filled in.
- **Steps:**
  1. Close the browser.
  2. Open the screen again and check the movements.
- **Expected:** an empty form and no movements saved.

## Resolution

To be filled in by the developer after triage.

| Finding | Decision (fixed / ticket / discarded) | Ticket or reason |
| --- | --- | --- |
| F1 | discarded | Decided in the ticket: a package that never had an inbound is split with amount 0. Its stock is always 0 or below, so the summary already shows the resulting stock in red before saving, which points to the purchase that was not recorded. Whether the summary should show the cost is F10 |
| F2 | discarded | Same as F2 of the #18 QA report (`MKA-18-stock-form.md`), F12 of the #23 one, F3 of the #25 one, F1 of the #26 one, F1 of the #31 one and F1 of the #35 one: quantities are whole units by decision (unit of measure postponed), and the value that stays is visible in the field and in the summary before saving |
| F3 | discarded | Same as F14 of the #18 QA report (`MKA-18-stock-form.md`): the owners do not usually write a thousands separator, and the value that stays is visible in the field and in the summary before saving. The number that is too long is F5 of the #30 one (`MKA-30-three-decimal-change.md`): the field keeps its previous value, which stays visible |
| F4 | ticket | [#27 Void movements](https://github.com/javier0097/MarketApp/issues/27): extended to also void splits, both movements together, and sales. A wrong split is voided and recorded again |
| F5 | discarded | Same as F11 of the #31 QA report (`MKA-31-sale-form.md`), and decided in the ticket: a split can leave the stock negative. The summary shows the resulting stock in red before saving and does not block it |
| F6 | discarded | Same as F1 of the #11 QA report (`MKA-11-product-list.md`), F6 of the #23 one, F4 of the #26 one and F4 of the #31 one: the joined code shows in the field and in the message, and clearing the field is easy. Clearing it automatically would let the code that failed go unnoticed. Nothing wrong is saved, because the joined code matches no product |
| F7 | fixed | The list is now hidden while the field shows an error and no product matches, so the whole message can be read. It comes back when the user types again. Same fix in "Ingresar stock", which shares the field |
| F8 | discarded | It will not happen in the store: a product sold in bulk is registered and received by the gram from the start, so there is no large sack to split. The limit of 10.000 units per package stays as the ticket set it |
| F9 | discarded | Same as F5 of the #18 QA report (`MKA-18-stock-form.md`), F11 of the #23 one, F14 of the #25 one, F7 of the #26 one and F13 of the #30 one: nothing wrong is saved, the errors only point at the fields still empty, and the scanner sends no Enter today. The cursor skips "Cantidad de paquetes" for the same reason: it goes to the first field with an error, and that one already starts at 1, the usual quantity |
| F10 | fixed | "Resumen" now shows the cost that the split will record, for example "Costo: Bs 33,333 · según el ingreso del 24/12/2026", or that the package has no recorded inbound (F1). The second part is discarded: a split keeps the cost known when it was recorded. If that cost was wrong, the split can be voided and recorded again once [#27 Void movements](https://github.com/javier0097/MarketApp/issues/27) is done |
| F11 | discarded | Same as F7 of the #18 QA report (`MKA-18-stock-form.md`), where the message was fixed and Tab was left as it is, without choosing the product. Nothing is saved, and the message says to choose the product from the list |
| F12 | discarded | Decided in the ticket: choosing the same product twice shows the error next to its field when saving, and records nothing. The frontend does not validate, and this rule lives in the backend |

## Manual test results

To be filled in by the developer after running the manual test cases.

| Case | Result (passed / failed / not run) | Decision (fixed / ticket / discarded) | Notes, ticket or reason |
| --- | --- | --- | --- |
| M1 | passed | | Simulated in the browser, without the physical scanner: three splits in a row instead of ten, with each code typed in one go and no Enter, as the store's scanner sends it. Each code landed whole in its field, and the three splits and the stock were right. With no Enter, the user moves to the next field with Tab between scans |
| M2 | passed | | Simulated as M1, with two barcodes in a row and no Enter: both codes joined in "Producto suelto", saving showed the error next to the field and nothing was recorded |
| M3 | passed | | Simulated with a test server and database. With the server stopped, saving showed "No se pudo conectar con el sistema. Verifique que el servidor esté iniciado." and kept the data. After starting it again, the second save recorded a single split |
| M4 | passed | | Simulated against a test database; the laptop was not turned off. Browser closed: of five splits whose connection was dropped right after sending them, four were recorded in full and one not at all. Shutdown: the server process was killed at a random moment during a series of splits, five times. In more than 500 splits no outbound was left without its inbound, the stock matched the movements and SQLite's integrity check passed. Once the last split was recorded but the server was killed before answering: saving it again would record it twice, as accepted in M5 of the #31 QA report (`MKA-31-sale-form.md`) |
| M5 | passed | | Simulated by loading the page again with the form partly filled in, not by closing the browser: the form was empty and nothing was recorded |
