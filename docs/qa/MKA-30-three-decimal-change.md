# QA report: three-decimal money change (MKA-30), all six affected screens

- **Date:** 2026-12-04 (date shown by the app)
- **URLs:**
  - `http://localhost:5130/` (Nuevo producto)
  - `http://localhost:5130/productos`
  - `http://localhost:5130/productos/{id}/editar`
  - `http://localhost:5130/inventario/ingresar`
  - `http://localhost:5130/inventario/movimientos`
  - `http://localhost:5130/inventario/movimientos/{id}/editar`
- **Data that already existed when I started:**
  - At least 100 products. Some examples:
    - Product 1: "Leche PIL entera 1L", code `7772106000019`, Bs 7,50.
    - Product 100: "QA vol 46 editado", `TMV00086`, Bs 46,75.
    - A second product has the same name "Leche PIL entera 1L" and code `7772106000040`.
  - 16 stock movements registered on 10/11/2026 (ids 1–16). Among them:
    - Movement 1: Leche PIL entera 1L `7772106000040`, 12 u., Bs 96,50, unit cost Bs 8,042.
    - Movement 2: Fideo Lazzaroni 400g, 20 u., Bs 96,50, unit cost Bs 4,825.
    - Movement 8: Tomate kg, 1 u., Bs 0,00, unit cost Bs 0,00.
  - No movements registered on 03/12/2026 or 04/12/2026.
  - `/productos` already failed on the very first load, before I created or changed anything (see F1).
- **Data I created:**
  - "QA30 Arroz a granel gramo" `7790300000000`, Bs 0,042
  - "QA30 Precio tope" `7790300000017`, Bs 0,005
  - "QA30 Azúcar gramo" `7790300000024`, Bs 0,01
  - "QA30 Pan suelto" `TMV00092` (id 106), created at Bs 0,50 and later edited to Bs 0,042
  - "QA30 Pan suelto" `TMV00093`, Bs 0,50. This is a duplicate, see F7.
- **Temporary change:** I edited movement 1 several times and restored it at the end to 12 u. / Bs 96,50.

## Summary

13 findings: **5 High**, **7 Medium**, **1 Low**. F11–F13 were found in the retest.

Two screens could not be checked for the new display rules because they fail to load their data:

- `/productos`: nothing was checked.
- `/inventario/ingresar`: I could not see the unit cost, the last unit cost, or the price of the chosen product.

Both were checked in a second session once F1 and F2 were fixed: see [Retest](#retest).

The most important ones:

- **F1 (High):** `/productos` always shows "Ocurrió un error inesperado. Referencia del incidente: …". The product list never appears, and users land there after saving or cancelling an edit.
- **F2 (High):** `/inventario/ingresar` never loads the products. Stock cannot be entered at all.
- **F3 (High):** Typing a thousands separator the way the app itself shows amounts saves the wrong amount. "1.250" becomes Bs 1,25 in "Costo total" and "Precio de venta".
- **F7 (High):** A double Enter in "Nuevo producto" saves the product but replaces the "Producto guardado" notice with three "Ingrese…" errors. Re-entering the product created a duplicate.
- **F11 (High):** The same double Enter in "Ingresar stock" saves the lot, and re-entering it doubled the stock (4 → 8) with no warning.
- **F4 (Medium):** A lot that cost money shows "Costo unitario: Bs 0,00" when the unit cost is below Bs 0,0005. A free lot looks the same.
- **F5 (Medium):** Pasting a number that is too long is silently ignored, and the field keeps its previous value.

## Retest

F1 and F2 kept `/productos` and `/inventario/ingresar` from loading, so the new display rules could not be checked on them, and stock could not be entered at all. Once both were fixed, the qa-tester ran a second session the same day (2026-12-04) on those two screens only. It visited `/productos/{id}/editar`, `/inventario/movimientos` and `/inventario/movimientos/{id}/editar` only to reach or check them.

Its new findings are F11–F13, and its manual test cases M8–M10. Where it found one of this report's findings again on another screen, it is added to that finding (F3, F4 and F6).

- **Data that already existed when the retest started:**
  - 107 products, including the five "QA30" products from the previous session:
    - "QA30 Arroz a granel gramo" `7790300000000`, Bs 0,042
    - "QA30 Precio tope" `7790300000017`, Bs 0,005
    - "QA30 Azúcar gramo" `7790300000024`, Bs 0,01
    - "QA30 Pan suelto" `TMV00092`, Bs 0,042
    - "QA30 Pan suelto" `TMV00093`, Bs 0,50
  - Products from earlier sessions with prices above today's maximum of Bs 9.999,99:
    - "test big number" `TMV00010`, Bs 1.234.567,00
    - "Bolsa plastica" `7772106000064`, Bs 1.000.000,00
  - Product id 18 (`7772106000095`, Bs 2,00) has an empty name.
  - Three products are named "Leche PIL entera 1L": `7772106000019`, `7772106000040` and `TMV00090`.
  - Movement 1 (Leche PIL entera 1L `7772106000040`, 12 u., Bs 96,50, unit Bs 8,042, dated 10/11/2026).
  - No movements registered on 04/12/2026.
- **Data I created or changed in the retest:**
  - "QA30 Arroz a granel gramo": price changed from Bs 0,042 to Bs 0,040.
  - Stock entries dated 04/12/2026:
    - Movement 39: `TMV00092`, 3 u., Bs 0,10
    - Movement 40: `TMV00092`, 1.000 u., Bs 42,00
    - Movement 41: `7790300000000`, 4 u., Bs 5,00
    - Movement 42: `7790300000000`, 4 u., Bs 5,00. This is the duplicate from F11. I later edited it to 4.000 u. to check the correction flow.
  - Final stock: `7790300000000` = 4.004, `TMV00092` = 1.003.

**Blocking findings, retested:**

| Previous finding | Result |
| --- | --- |
| F1: `/productos` always showed "Ocurrió un error inesperado" | **Resolved.** The list loads ("107 productos"). Saving or cancelling in "Editar producto" returns to a working list. After a save it shows "Producto guardado — QA30 Arroz a granel gramo · 7790300000000 · Bs 0,04". |
| F2: "Ingresar stock" stuck in "Cargando productos…" | **Resolved.** Products load, can be chosen from the list or by typing or scanning the code and pressing Enter, and stock entries can be saved. |
| F9: an existing product was reported as not existing | **Resolved.** Scanning `7790300000000` + Enter selects "QA30 Arroz a granel gramo". |

**New display rules: all correct.**

- **Product list:** "Bs 0,042", "Bs 0,005", "Bs 0,01", "Bs 0,50", "Bs 7,50", "Bs 9.999,99". After changing 0,042 to 0,040 the list shows "Bs 0,04".
- **"Ingresar stock":**
  - The chosen product line shows "precio de venta Bs 0,042".
  - The summary shows "Costo unitario: Bs 0,033", "Bs 1,25" and "Bs 3,333".
  - The previous cost shows "Costo unitario anterior (10/11/2026): Bs 8,042".
  - After correcting a stock entry, the previous cost shows the corrected value ("Bs 0,001").
  - The movements list matches what the summary showed.

## Findings

### F1. `/productos` always fails with "Ocurrió un error inesperado"

- **Severity:** High
- **Origin:** own testing
- **Relevant data:**
  - The existing database described above.
  - The error appeared on the first visit of the session, before I created anything, and kept appearing after I created products with 3-decimal prices.
  - The product edit page (`/productos/1/editar`, `/productos/106/editar`) loads fine.
- **Steps:**
  1. Open `http://localhost:5130/productos`.
  2. Wait a few seconds.
  3. Reload the page.
- **Expected:** The product list, with prices shown with 2 decimals, or 3 when the third is not 0 (e.g. "Bs 0,042").
- **Actual:**
  - Only the title "Productos" and the alert "Ocurrió un error inesperado. Referencia del incidente: 985e6dc1" appear.
  - The same happens on every visit, with references `ef0284e8`, `436fde58` and `44790839`.
  - After saving changes in "Editar producto", the app goes to this page. So the user sees only the error and gets no confirmation that the change was saved. I reopened `/productos/106/editar`, and the change (Bs 0,042) had been saved.
  - The "Cancelar" link in "Editar producto" also leads here.
  - None of the new price display rules could be checked on this screen.

### F2. "Ingresar stock" cannot load products, so stock cannot be entered

- **Severity:** High
- **Origin:** own testing
- **Relevant data:**
  - Same database as F1.
  - Product "QA30 Arroz a granel gramo" with code `7790300000000` existed (created and confirmed with "Producto guardado" a few minutes earlier).
- **Steps:**
  1. Open `http://localhost:5130/inventario/ingresar`.
  2. Type "QA30" in "Producto".
  3. Wait 10 seconds.
- **Expected:** The product list appears, so a product can be chosen and the unit cost and price can be checked with the new 2/3-decimal format.
- **Actual:**
  - On load the alert "Ocurrió un error inesperado. Referencia del incidente: 9cf80a80" appears. On another load it was `54d1608d`.
  - The dropdown under "Producto" shows "Cargando productos…" forever.
  - No product can be chosen, so no stock entry can be saved.
  - These new display rules could not be checked: "Costo unitario", "Último costo unitario", and the price of the chosen product with 3 decimals.

### F3. Typing a thousands separator with a dot ("1.250") is read as a decimal and saves Bs 1,25

- **Severity:** High
- **Origin:** web research — decimal/thousands separator ambiguity in comma locales
- **Relevant data:**
  - Movement 1 (12 u., Bs 96,50).
  - New product form, empty.
  - The app shows thousands with a dot everywhere: "Bs 9.999,99" and "Bs 99.999,99" in its own messages, and "1.000 u." and "2.000" in the movements list. So "1.250" is how a user would naturally write one thousand two hundred fifty.
- **Steps:**
  1. Open `/inventario/movimientos/1/editar`.
  2. Clear "Costo total" and type `1.250` key by key.
  3. Press Tab.
  4. Repeat on `/` in "Precio de venta".
- **Expected:** One of these:
  - The field takes Bs 1.250,00.
  - Or the field refuses the dot as a thousands separator, with a clear message.
  - In either case, the same input should not mean different amounts depending on how it was entered.
- **Actual:**
  - "Costo total" becomes "1,25", and the summary shows "Costo unitario: Bs 8,042 → Bs 0,104".
  - "Precio de venta" also becomes "1,25".
  - There is no warning in either field.
  - Pasting `1.250,50` into the same field gives "1250,50", read correctly as thousands. So the dot means "decimal" when typed and "thousands" when pasted.
  - A user who types a lot cost of Bs 1.250 and does not look closely saves Bs 1,25.
- **Retest, in "Ingresar stock":** with "QA30 Pan suelto" `TMV00093` and `3` in "Cantidad", typing `1.250` key by key in "Costo total" and pressing Tab shows "1,25", and the summary shows "Costo unitario: Bs 0,417". There is no warning.

### F4. A unit cost below Bs 0,0005 is shown as "Bs 0,00", the same as a free lot

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:**
  - Movement 1 temporarily changed to 1000 u. and Bs 0,40 total, then restored.
  - Movement 8 (Tomate kg) is a real free lot: Bs 0,00 total, unit cost "Bs 0,00".
- **Steps:**
  1. Open `/inventario/movimientos/1/editar`.
  2. Set "Cantidad" to `1000` and "Costo total" to `0,40`, then press Tab.
  3. Read the "Resumen".
  4. Press "Guardar cambios".
  5. Set "Fecha de registro" to 10/11/2026 in the list.
- **Expected:** The unit cost (Bs 0,0004) is shown in a way that does not look like zero, or the user is warned that the cost per unit is too small to show.
- **Actual:**
  - The summary shows "Costo unitario: Bs 8,042 → Bs 0,00".
  - After saving, the list row shows "Bs 0,40" in "Monto total" and "Bs 0,00" in "Costo unitario", identical to the free Tomate kg lot.
  - With 0,50 the summary shows "Bs 0,001". With 9,00 for 2000 u. (0,0045) the summary and the list both show "Bs 0,005", so rounding is consistent between them.
  - Rounding to 3 decimals also distorts gram-priced costs by several percent. For example, 0,0045 is shown as 0,005, which is 11% higher.
- **Retest, in "Ingresar stock" and "Costo unitario anterior":**
  - With `TMV00092`, `1000` in "Cantidad" and `0,40` in "Costo total", the summary shows "Costo unitario: Bs 0,00" for a lot that cost Bs 0,40.
  - Changing movement 42 to 4000 u. (Bs 5,00 total) shows "Costo unitario: Bs 1,25 → Bs 0,001". Scanning `7790300000000` afterwards shows "Costo unitario anterior (04/12/2026): Bs 0,001".
  - The real cost is Bs 0,00125, so the value shown is 20% lower.

### F5. Pasting a value that is too long is silently ignored, and the field keeps its old value

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:**
  - "Editar ingreso" for movement 1, with "Costo total" = 96,00.
  - "Nuevo producto" with "Precio de venta" = 0,042.
- **Steps:**
  1. On `/inventario/movimientos/1/editar`, select all in "Costo total" and paste `1234567,891`.
  2. On `/`, with "Precio de venta" = 0,042, select all and paste `1234567`.
  3. On `/`, paste `0,0425` into "Precio de venta".
  4. On `/inventario/movimientos/1/editar`, type `1234567,891` key by key in "Costo total".
  5. On the same screen, type `1,255` key by key in "Costo total".
- **Expected:** The field shows what was pasted and says it is too large or has too many decimals, or it clearly refuses the paste. The old value should not silently remain.
- **Actual:**
  - Step 1: the field still shows "96,00".
  - Step 2: the field still shows "0,042". Nothing tells the user the paste failed. If they press "Guardar", the old value is saved as if it were the new one.
  - Step 3: the value is cut to "0,042" without notice.
  - Step 4: the field shows "123456,89". The 7th digit and the 3rd decimal are dropped without notice.
  - Step 5: the field shows "1,25". The third decimal is dropped without notice, while the unit cost in the summary does use 3 decimals.
  - Each over-long input is handled in a different way: ignored, cut, or partly kept.

### F6. The money fields accept 6 integer digits, but values above the maximum are only rejected after pressing Guardar

- **Severity:** Low
- **Origin:** own testing
- **Relevant data:** Product id 106 ("QA30 Pan suelto", Bs 0,042). Movement 1.
- **Steps:**
  1. On `/productos/106/editar`, type `9999,991` in "Precio de venta" and press Tab.
  2. Press "Guardar cambios".
  3. On `/inventario/movimientos/1/editar`, type `123456,89` in "Costo total", press Tab, then press "Guardar cambios".
- **Expected:** The user is told that the value is over the maximum as soon as they leave the field. Ideally the field does not let them type a 5th or 6th integer digit that can never be valid.
- **Actual:**
  - Nothing happens on Tab. The "Cambios" box even shows "Precio de venta: Bs 0,042 → Bs 9.999,991".
  - Only after "Guardar" do the messages appear: "El precio de venta debe estar entre Bs 0,001 y Bs 9.999,99." and "El costo total debe estar entre Bs 0,00 y Bs 99.999,99."
  - The field shows "123456,89" without a thousands separator, while the message uses "Bs 99.999,99", so comparing the two is harder.
  - The messages themselves are clear.
- **Retest, in "Ingresar stock":** with `TMV00093` and `3` in "Cantidad", typing `1234567` key by key in "Costo total" drops the 7th digit without notice ("123456"). The summary shows "Costo unitario: Bs 41.152,00" as if it were valid, and only Enter shows "El costo total debe estar entre Bs 0,00 y Bs 99.999,99."

### F7. Double Enter in "Nuevo producto" hides the "Producto guardado" notice and led to a duplicate product

- **Severity:** High
- **Origin:** own testing
- **Relevant data:** No product named "QA30 Pan suelto" existed before.
- **Steps:**
  1. Open `/`.
  2. Type "QA30 Pan suelto" in "Nombre".
  3. Check "Sin código de barras".
  4. Type `0,5` in "Precio de venta".
  5. Press Enter twice quickly.
  6. Seeing only errors, enter the same product again and press Enter once.
- **Expected:** The second Enter does nothing (or is ignored), and the notice "Producto guardado" stays visible. A product with the same name as an existing one is at least flagged.
- **Actual:**
  - The first Enter saves the product (`TMV00092`, checked on `/productos/106/editar`).
  - The second Enter submits the empty form. The notice disappears and three errors appear: "Ingrese el nombre del producto.", "Ingrese el precio de venta." and "Ingrese el código del producto."
  - The user believes the save failed. Entering it again shows "Producto guardado — QA30 Pan suelto · TMV00093 · Bs 0,50".
  - Two identical products now exist, `TMV00092` and `TMV00093`, with no warning.

### F8. After saving an edited movement, the list goes back to today and the edited row is not visible

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** Movement 1, registered on 10/11/2026. No movements registered today (04/12/2026).
- **Steps:**
  1. Open `/inventario/movimientos`.
  2. Set "Fecha de registro" to 10/11/2026.
  3. Click "Editar" on the "Leche PIL entera 1L · 7772106000040" row.
  4. Change "Costo total" and press "Guardar cambios".
- **Expected:** The user returns to the list for 10/11/2026 and can see the changed row with its new unit cost.
- **Actual:**
  - The notice "Ingreso guardado — Leche PIL entera 1L · 1.000 u. · Bs 0,40 · martes, 10 de noviembre de 2026" appears.
  - However, "Fecha de registro" is back to 04/12/2026, and the list says "Todavía no se registraron movimientos hoy. Aquí aparecen los ingresos y salidas de stock del día."
  - To check the new unit cost, the user has to pick the date again after every edit.

### F9. "Ingresar stock" says an existing product does not exist, and hides the real error

- **Severity:** Medium
- **Origin:** own testing
- **Relevant data:** The product with code `7790300000000` existed. The page had already shown "Ocurrió un error inesperado…" (F2).
- **Steps:**
  1. Open `/inventario/ingresar`.
  2. In "Producto", type `7790300000000` (as the scanner would) and press Enter.
- **Expected:** The user is told that the products could not be loaded, not that the product does not exist.
- **Actual:**
  - The error alert disappears.
  - "Producto" shows "«7790300000000» no es el nombre ni el código de ningún producto. Elija uno en la lista que aparece al escribir o escanee el código de barras del producto."
  - "Cantidad" and "Costo total" show "Ingrese la cantidad de unidades del lote." and "Ingrese el costo total del lote."
  - A user would conclude the product was never created and might create it again.

### F10. In the movement edit summary, a unit cost that rounds to whole cents loses its 3rd decimal, so the two sides of the arrow look different

- **Severity:** Low
- **Origin:** own testing
- **Relevant data:** Movement 1 (12 u., Bs 96,50, unit Bs 8,042).
- **Steps:**
  1. Open `/inventario/movimientos/1/editar`.
  2. Change "Costo total" to `96` and press Tab.
- **Expected:** Both sides of the arrow use the same number of decimals, which makes the comparison easier to read.
- **Actual:**
  - The summary shows "Costo unitario: Bs 8,042 → Bs 8,00". This matches the stated rule (show the 3rd decimal only when it is not 0).
  - Side by side, "8,042 → 8,00" reads at first glance like a different scale.
  - Cosmetic. Reported only so the rule is a conscious choice for comparisons.

### F11. Double Enter in "Ingresar stock" hides "Ingreso guardado", and re-entering duplicates the stock

- **Severity:** High
- **Origin:** own testing, in the retest (confirmed by web research — duplicate submission of goods receipts)
- **Relevant data:** "QA30 Arroz a granel gramo" `7790300000000`, stock 0 and no earlier stock entries.
- **Steps:**
  1. Open `/inventario/ingresar`.
  2. In "Producto", type `7790300000000` and press Enter (as the scanner does).
  3. Type `4` in "Cantidad" and `5` in "Costo total".
  4. Press Tab, then press Enter twice quickly.
  5. Seeing only errors, enter the same lot again: scan `7790300000000`, type `4` and `5`, press Enter.
- **Expected:**
  - The second Enter is ignored and "Ingreso guardado" stays visible.
  - If the user enters the same lot again right away, the app at least asks whether it is a repeat.
- **Actual:**
  - The first Enter saves the entry.
  - The second Enter submits the empty form, and the notice is replaced by "Falta el producto. Búsquelo por nombre o código, o escanee su código de barras.", "Ingrese la cantidad de unidades del lote." and "Ingrese el costo total del lote."
  - Scanning the product again shows "Stock actual: 4", but a user who believes the save failed does not look at that.
  - The second entry is saved with "Ingreso guardado — QA30 Arroz a granel gramo · 4 u. · Bs 5,00 · viernes, 4 de diciembre de 2026".
  - The product list now shows stock "8" for 4 units received. The movements list has two identical rows (movements 41 and 42).
  - This is the same behaviour as F7 ("Nuevo producto"). Here the result is wrong stock instead of a duplicate product.

### F12. Nothing warns when the unit cost is many times the sale price (kilos entered for a product sold by the gram)

- **Severity:** Medium
- **Origin:** own testing, in the retest (confirmed by web research — unit of measure mismatch on receiving, e.g. kilograms versus grams)
- **Relevant data:** "QA30 Arroz a granel gramo" `7790300000000`, sale price Bs 0,04 per unit (gram).
- **Steps:**
  1. Open `/inventario/ingresar`.
  2. Scan `7790300000000`.
  3. Type `4` in "Cantidad" (4 kilos, meant as 4000 grams) and `5` in "Costo total".
  4. Press Tab and read the summary.
  5. Press "Guardar ingreso".
- **Expected:** The summary or a confirmation tells the user that the unit cost (Bs 1,25) is far above the sale price (Bs 0,04), so they can check the quantity before saving.
- **Actual:**
  - The summary shows "Stock: 0 → 4" and "Costo unitario: Bs 1,25".
  - The chosen product line shows "precio de venta Bs 0,04" a few lines above, but there is no warning, and the entry saves normally.
  - The same happens in "Editar ingreso".
  - With prices now per gram, entering kilos instead of grams is an easy mistake. It leaves the stock 1000 times too small, and only the unit cost reveals it.

### F13. Every scan in "Ingresar stock" shows "Ingrese la cantidad…" and "Ingrese el costo total…" before the user has typed anything

- **Severity:** Medium
- **Origin:** own testing, in the retest
- **Relevant data:** Any existing product, for example `TMV00092` or `7790300000000`.
- **Steps:**
  1. Open `/inventario/ingresar`.
  2. Type `TMV00092` in "Producto" and press Enter, as a USB scanner does after each code.
- **Expected:** The product is selected and the cursor moves to "Cantidad", without errors. The Enter sent by the scanner only confirms the product.
- **Actual:**
  - The product is selected ("Elegido: QA30 Pan suelto · TMV00092 · precio de venta Bs 0,042") and the cursor goes to "Cantidad".
  - At the same time, both fields turn red: "Ingrese la cantidad de unidades del lote." and "Ingrese el costo total del lote."
  - This happens on every scan, so when loading hundreds of items the user sees errors on every product. Red errors stop meaning anything, which makes real errors (like F11) easier to miss.

## Manual test cases

### M1. Product list shows prices with 2 or 3 decimals (after F1 is fixed)

- **Preconditions:** F1 fixed. Products exist at Bs 0,042, Bs 0,005, Bs 0,01, Bs 0,50 and Bs 7,50 (for example the QA30 products and "Leche PIL entera 1L").
- **Steps:**
  1. Open `/productos`.
  2. Find each product.
  3. Open one with Bs 0,042, change it to Bs 0,040, save, and return to the list.
- **Expected:** The list shows "Bs 0,042", "Bs 0,005", "Bs 0,01", "Bs 0,50" and "Bs 7,50". After the edit it shows "Bs 0,04". The list loads without an error.

### M2. "Ingresar stock" with a physical barcode scanner and a gram-priced product (after F2 is fixed)

- **Preconditions:** F2 fixed. Product "QA30 Arroz a granel gramo" `7790300000000` at Bs 0,042 exists. A USB scanner is connected and configured to send Enter after the code. A printed EAN-13 label for `7790300000000` is available.
- **Steps:**
  1. Open `/inventario/ingresar`.
  2. Scan the label.
  3. Check the product shown and its price.
  4. Type quantity `25000` and cost total `212,50`.
  5. Read "Costo unitario" and "Último costo unitario".
  6. Save.
  7. Scan again and repeat with quantity `1000` and cost `0,40`.
- **Expected:**
  - The product is selected by the scan, and its price is shown as "Bs 0,042".
  - The unit cost is "Bs 0,009" for the first lot. For the second lot it is shown in a way that does not read as zero (see F4).
  - The scanner's Enter does not save a half-filled form or show misleading errors.

### M3. Loading many products quickly with a scanner in "Nuevo producto"

- **Preconditions:** A USB scanner configured to send Enter. 20 printed barcodes of products that are not yet in the system.
- **Steps:**
  1. Open `/`.
  2. For each product, type the name, press Tab, type a price (mix `0,042`, `0,5`, `12`, `7.5` with the numeric keypad), press Tab, and scan the code.
  3. Do not press Tab or click after the price on some of them. Let the scanner's Enter save directly from "Código".
- **Expected:** Each product is saved with exactly the typed price, and the notice "Producto guardado" shows that price ("Bs 0,042", "Bs 0,50", "Bs 12,00", "Bs 7,50"). No product is saved twice, and no notice is replaced by "Ingrese…" errors (see F7).

### M4. Numeric keypad decimal key on the store laptop

- **Preconditions:** The store's Windows laptop, with its real keyboard layout and regional settings (Spanish, Bolivia).
- **Steps:**
  1. In "Precio de venta" on `/`, type `0`, then the numeric keypad's decimal key, then `042`.
  2. Repeat in "Costo total" on `/inventario/movimientos/{id}/editar` with `12`, decimal key, `5`.
  3. Type `1`, decimal key, `250` in "Costo total".
- **Expected:**
  - The keypad's decimal key works as the decimal comma: "0,042" and "12,50".
  - It is clear to the user what "1.250" / "1,250" means in each field (see F3).

### M5. Existing data keeps its value after the database update to thousandths

- **Preconditions:** A copy of the store's real database from before MKA-30. The new version installed on a test machine.
- **Steps:**
  1. Note 5 product prices and 5 movement totals and unit costs from the old version.
  2. Apply the update.
  3. Open `/productos`, `/inventario/movimientos` (on the dates of those movements), and the edit page of each noted product and movement.
- **Expected:**
  - Every screen loads without "Ocurrió un error inesperado". F1 appeared on the QA database already before any change, so the data conversion is a suspect.
  - Every price and amount is exactly the same as before, for example Bs 7,50 stays Bs 7,50 and not Bs 0,0075 or Bs 7.500,00. Unit costs differ only by the new display rule.

### M6. The server stops while saving a 3-decimal price

- **Preconditions:** The app is running. Product id 106 is at Bs 0,042.
- **Steps:**
  1. Open `/productos/106/editar`.
  2. Change the price to `0,045`.
  3. Stop the server.
  4. Press "Guardar cambios".
  5. Start the server and reopen the page.
- **Expected:** A clear Spanish message says the change could not be saved and the user should try again. The typed value stays in the field. After restarting, the price is still Bs 0,042, not a partial or rounded value.

### M7. The browser or laptop closes in the middle of a stock entry edit

- **Preconditions:** Movement 1 at 12 u. / Bs 96,50.
- **Steps:**
  1. Open `/inventario/movimientos/1/editar`.
  2. Change "Costo total" to `0,40` and "Cantidad" to `1000`.
  3. Close the browser (or turn off the laptop) without pressing "Guardar cambios".
  4. Reopen the app and the same movement.
- **Expected:** The movement is unchanged (12 u., Bs 96,50, unit Bs 8,042), and the list shows the same values.

### M8. Physical scanner and fast keyboard entry in "Ingresar stock": no double save

- **Preconditions:**
  - A USB scanner configured to send Enter after the code.
  - Printed EAN-13 labels for 10 existing products, including `7790300000000`.
  - Note the current stock of each product.
- **Steps:**
  1. Open `/inventario/ingresar`.
  2. For each label: scan it, type the quantity, press Tab, type the cost, and press Enter.
  3. On two of the products, press Enter twice out of habit after the cost.
  4. On one product, scan the next label while the previous entry is still saving.
- **Expected:**
  - Each lot is saved exactly once, and "Ingreso guardado" stays visible after each save.
  - No scan's Enter saves a half-filled form.
  - The final stock of each product equals its previous stock plus the quantity received.

### M9. The server stops while saving a stock entry, then the user retries

- **Preconditions:** The app is running. A product with known stock, e.g. "QA30 Pan suelto" `TMV00093` with stock 0.
- **Steps:**
  1. Open `/inventario/ingresar`.
  2. Choose `TMV00093` and type `3` and `10`.
  3. Stop the server.
  4. Press "Guardar ingreso" and read the message.
  5. Start the server and press "Guardar ingreso" again.
- **Expected:**
  - Step 4 shows a clear Spanish message that the entry was not saved and should be tried again. The typed values stay in the form.
  - After step 5, "Stock actual" is 3, not 6. The movements list has one entry with "Costo unitario" "Bs 3,333".

### M10. The browser or laptop closes in the middle of a stock entry

- **Preconditions:** A product with known stock, e.g. `TMV00093` with stock 0.
- **Steps:**
  1. Open `/inventario/ingresar`.
  2. Choose `TMV00093` and type `3` and `10`.
  3. Close the browser (or turn off the laptop) without saving.
  4. Reopen the app.
  5. Check the product in `/productos` and today's `/inventario/movimientos`.
- **Expected:** The stock is still 0, there is no movement for the product, and "Ingresar stock" opens with an empty form.

## Resolution

To be filled in by the developer after triage.

| Finding | Decision (fixed / ticket / discarded) | Ticket or reason |
| --- | --- | --- |
| F1 | fixed | Not a code bug: two QA products saved on 2026-10-25, before the price limit existed, cost Bs 12.345.670 and no longer fit an `int` once the migration to thousandths multiplied them by 10. Their price in the QA database was set to the maximum, Bs 9.999,99 |
| F2 | fixed | Same cause as F1: the screen loads its products from the same request that failed |
| F3 | discarded | Same as F1 of the #4 QA report (`MKA-4-product-form.md`), F3 of the #18 one and F2 of the #25 one: the owners do not usually write a thousands separator, and the field and the summary show the value that stays before saving |
| F4 | discarded | A unit cost below Bs 0,0005 is not realistic: it means Bs 0,50 per kilo bought by the gram. In the list, `Monto total` (Bs 0,40) tells it apart from a free lot. Showing 0,0045 as 0,005 only affects the display: the saved total is exact. The 20% gap found in the retest comes from Bs 5 for 4000 grams (Bs 1,25 per kilo), which is not a realistic cost either |
| F5 | discarded | As F6 of the #15 QA report (`MKA-15-product-edit.md`) and F11 and F17 of the #18 one: the field shows the value that stays before saving, and nothing is saved other than what is shown |
| F6 | discarded | As F4 of the #15 QA report (`MKA-15-product-edit.md`): the error appears next to the field to correct, and `Cambios` shows the value. The 6-digit limit keeps the value within an `int` in thousandths. The field has no thousands separator, as decided in F16 of the #4 one |
| F7 | discarded | Same as F5 of the #4 QA report (`MKA-4-product-form.md`) and F6 of the #18 one. The product list now shows whether the product was saved, and products with the same name are covered by #12 |
| F8 | discarded | Same as F5 of the #25 QA report (`MKA-25-inbound-edit.md`): the `Ingreso guardado` alert shows the saved values; keeping the date and search is not needed for this ticket |
| F9 | discarded | It only happens when the server fails to load the products, and the screen already shows that error when it opens. Not related to this ticket |
| F10 | discarded | It follows the rule decided in this ticket: the third decimal is shown only when it is not zero |
| F11 | discarded | Same as F6 of the #18 QA report (`MKA-18-stock-form.md`): a double Enter right after saving is rare, and choosing the product again to re-enter the lot shows the stock that already includes it |
| F12 | discarded | The summary shows "Stock: 0 → 4" and "Costo unitario: Bs 1,25", with the sale price of Bs 0,04 a few lines above, and users check the screen before saving |
| F13 | discarded | Same as F5 of the #18 QA report (`MKA-18-stock-form.md`), F11 of the #23 one and F7 of the #26 one: nothing wrong is saved, the errors only point at the fields still empty, and the scanner sends no Enter today |

## Manual test results

To be filled in by the developer after running the manual test cases.

| Case | Result (passed / failed / not run) | Decision (fixed / ticket / discarded) | Notes, ticket or reason |
| --- | --- | --- | --- |
| M1 | passed | | Checked by the qa-tester in the retest: the list showed every price as expected, and Bs 0,04 after the edit |
| M2 | not run | discarded | #30 does not change scanning, and the store's scanner sends no Enter today. The retest checked choosing the product by code + Enter, its price "Bs 0,042" and unit costs with three decimals. A lot of Bs 0,40 for 1000 units showing "Bs 0,00" is F4, discarded |
| M3 | not run | discarded | As M1 of the #4 QA report (`MKA-4-product-form.md`): the store's scanner sends nothing after the code, so it never saves on its own. The double save is F7, discarded. Prices with three decimals were checked by the qa-tester (Bs 0,042, Bs 0,005, Bs 0,01 saved and shown as typed), and the keypad decimal key passed in M5 of the #4 report |
| M4 | not run | discarded | Already checked: the keypad decimal key passed in M5 of the #4 QA report (`MKA-4-product-form.md`) and M7 of the #25 one, and a third decimal is typed after it like any other digit. The thousands case is F3, discarded |
| M5 | not run | | To be run on a copy of the store's database before deploying to the store laptop, together with the changes that will be deployed with this one. It also checks that no amount overflows an `int` once multiplied by 10, as happened in F1 |
| M6 | not run | discarded | Already checked: a save with the server stopped passed in M6 of the #4 QA report (`MKA-4-product-form.md`) and M5 of the #15 one. The price travels as a whole number of thousandths, so a third decimal does not change how it is saved |
| M7 | not run | discarded | Already checked: closing the browser or cutting the power during an inbound edit passed in M4 of the #25 QA report (`MKA-25-inbound-edit.md`). Unsaved changes only live in the tab, and the thousandths do not change how the inbound is saved |
| M8 | not run | discarded | The store's scanner sends no Enter today, so a scan never saves on its own. The double Enter is F11, discarded |
| M9 | not run | discarded | Already checked: it is M3 of the #26 QA report (`MKA-26-stock-product-list.md`), which passed |
| M10 | not run | discarded | Already checked in M4 of the #26 QA report (`MKA-26-stock-product-list.md`), which passed |
