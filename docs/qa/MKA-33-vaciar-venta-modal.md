# QA report: Registrar venta, confirmation modal of "Vaciar venta"

- **Date:** 2026-12-27
- **URL:** http://localhost:5130/ventas/registrar
- **Data that already existed:** 115 products and no sales dated 27/12/2026. Products used:
  - `7772106000071` Fideo Lazzaroni 400g, Bs 6,50, stock 64
  - `TMV00094` QA35 Queso gramo, Bs 0,042, stock -704
  - `TMV00041` QA vol 01, Bs 1,00, stock 299.997
  - `TMV00003` Huevo unidad, Bs 1,00, stock 424
  - `7772106000088` Galletas María (very long name), Bs 4,20, stock 4
- **Data created by this session:** sale #31 (1 × Fideo Lazzaroni 400g, cash, paid with Bs 10,00). The stock of that product went from 64 to 63.
- **How scans were simulated:** the code was typed key by key, followed by Enter, on the element that had the focus. No physical scanner was used (see M1 to M3).

## Summary

9 findings: 1 High, 6 Medium, 2 Low.

The main path works: the modal opens, cancelling keeps the whole sale, and confirming clears products, payment, QR and note. A sale saved right after emptying another one contained only its own data.

- **F1 (High):** leaving the screen (menu, back button, reload) discards the sale without asking.
- **F2 (Medium):** a product scanned while the modal is open is lost without notice, or empties the sale.
- **F3 (Medium):** a double click on "Vaciar venta" opens and closes the modal, so the button seems to do nothing.
- **F4 (Medium):** a double click inside the modal leaves no field focused, so what is typed next goes nowhere.
- **F5 (Medium):** text left in "Producto" survives the emptying and spoils the next scan.
- **F6 (Medium):** "Quitar" on the only product erases payment and note without asking.
- **F7 (Medium):** with a narrow window or large zoom, the product list cannot be read.
- **F8 (Low):** the modal says payment and note will be erased even when there are none.
- **F9 (Low):** the modal does not say that the chosen date is kept.

Checked and working:

- The focus starts on "Cancelar". Tab and Shift+Tab stay inside the modal. Enter and Space activate the focused button.
- "Cancelar", Escape and a click outside the modal keep products, quantities, payment and note.
- After a single click or a key press, the focus returns to "Producto".
- The text uses the right singular and plural: "Se quitará 1 producto." / "Se quitarán 2 productos."
- A sale whose quantity is blank can be emptied.
- The modal fits and can be read in a 683 × 384 window.

## Findings

### F1. Leaving the screen discards the sale in progress without asking

- **Severity:** High
- **Origin:** `own testing`
- **Relevant data:** a sale in progress with 1 × Fideo Lazzaroni 400g; in the reload test, also the note "QA33 recarga" and the date 20/12/2026
- **Steps:**
  1. Scan `7772106000071`.
  2. Leave in any of these ways:
     - Click "Ver ventas" in the menu, then press the browser's back button.
     - Open the modal with "Vaciar venta" and press the browser's back button.
     - Open the modal and load the same address again.
- **Expected:** a warning before losing the sale, as "Vaciar venta" now gives, or the sale still there on return.
- **Actual:** no warning. In the menu and reload cases the screen came back empty, with "Escanee o busque un producto para agregarlo a la venta."; the reload also set the date back to today. In the back button case the app went to "Ver productos". The new modal protects only one of the ways to lose a sale. I do not know whether this behavior is older than this change.

### F2. A product scanned while the modal is open is lost, or empties the sale

- **Severity:** Medium. It needs a scan with the modal open, but then a product can be missing from the sale without anyone noticing.
- **Origin:** `own testing`
- **Relevant data:** sale with Fideo Lazzaroni 400g and QA35 Queso gramo; scanned code `7772106000026` (Arroz Grano de Oro 1kg, an existing product)
- **Steps:**
  1. Scan two products and click "Vaciar venta".
  2. With the modal open and the focus on "Cancelar", scan `7772106000026`.
  3. Open the modal again, press Tab to move to the red "Vaciar venta" button, and scan the same code.
- **Expected:** the scan does not operate the modal's buttons, or the user is told that the product was not added.
- **Actual:** the Enter sent by the scanner presses the focused button.
  - On "Cancelar": the modal closes, the product is not added and there is no message.
  - On the red button: the sale is emptied.

### F3. A double click on "Vaciar venta" opens and closes the modal at once

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** sale with 2 × Fideo Lazzaroni 400g
- **Steps:**
  1. Scan `7772106000071` twice.
  2. Double click "Vaciar venta", at the right of "Producto".
- **Expected:** the modal stays open.
- **Actual:** one second later there is no modal and the sale is unchanged. Same result both times I tried. The second click probably lands outside the modal, which counts as cancelling. No data is lost, but for someone used to double clicking the button does not work and nothing explains why.

### F4. A double click on a button of the modal leaves no field focused

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** sale with Fideo Lazzaroni 400g
- **Steps:**
  1. Scan a product and click "Vaciar venta".
  2. Double click the red "Vaciar venta" button of the modal.
  3. Without clicking anywhere, type or scan.
- **Expected:** the focus returns to "Producto", as it does with a single click.
- **Actual:** the sale is emptied, but "Producto" is not focused. I typed "77" and it did not appear anywhere. A full scan would be lost the same way. The focus is also lost with a double click on "Cancelar" (the sale is kept).

### F5. Text left in "Producto" survives the emptying and spoils the next scan

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** sale with QA vol 01; "leche" typed in "Producto" without choosing a result
- **Steps:**
  1. Scan `TMV00041`.
  2. Type "leche" in "Producto" and choose nothing.
  3. Click "Vaciar venta" and confirm.
  4. Scan `7772106000071`.
- **Expected:** "Producto" is empty after emptying the sale, and the scan adds the product.
- **Actual:** "leche" is still there with the cursor after it. The scan is added to that text and the product does not enter the sale: "Ningún producto coincide con «leche7772106000071»." The user has to clear the field and scan again.

### F6. "Quitar" on the only product erases payment and note without asking

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** sale with 1 × Fideo Lazzaroni 400g, "Pagó con" 50, note "QA33 nota al quitar"
- **Steps:**
  1. Scan `7772106000071`, enter 50 in "Pagó con" and write a note.
  2. Click "Quitar" on the only row.
  3. Scan `TMV00041`.
- **Expected:** the same question as "Vaciar venta", since the result is the same, or payment and note kept. A typical case is removing a wrong product to scan the right one.
- **Actual:** the sale is emptied with no question. When the next product is scanned, "Pagó con" and "Nota" are blank.

### F7. With a narrow window or large zoom, the product list cannot be read

- **Severity:** Medium
- **Origin:** `web research — repeat the dialog checks at 200% zoom`
- **Relevant data:** window 683 px wide, about what a 1366 px laptop gives at 200% zoom or with the browser on half the screen; sale with QA35 Queso gramo and Fideo Lazzaroni 400g
- **Steps:**
  1. Scan the two products.
  2. Make the window 683 px wide.
- **Expected:** names and quantities can be read, so the user can check the sale before emptying or saving it.
- **Actual:** product names are written one letter per line, the quantity box covers part of the name, the headers "Producto" and "Cantidad" overlap, and the stock is cut at the right edge. The modal itself looks fine. At 1366 px everything looks right. I did not look for the exact width where it breaks.

### F8. The modal announces that payment and note will be erased even when there are none

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** sale with 2 × Fideo Lazzaroni 400g, "Pagó con" and "Nota" blank, "Pago por QR" not checked
- **Steps:**
  1. Scan `7772106000071` twice.
  2. Click "Vaciar venta" without entering payment or note.
- **Expected:** the message mentions only what will really be lost.
- **Actual:** "Se quitará 1 producto. También se borrarán el pago y la nota." The user may wonder which payment and which note. It also says "1 producto" when the sale has 2 units of it.

### F9. The modal does not say that the chosen date is kept

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** date changed to 20/12/2026
- **Steps:**
  1. Change "Fecha" to 20/12/2026 and scan a product.
  2. Click "Vaciar venta" and confirm.
- **Expected:** either the date returns to today, or the modal says it will be kept.
- **Actual:** the date stays at 20/12/2026 and the modal does not mention it. The screen does show "Fecha de la venta: domingo, 20 de diciembre de 2026 (no es hoy)" in bold, which lowers the risk. Keeping it may be on purpose, to enter several sales of a past day.

## Manual test cases

### M1. Physical scanner with the modal open

- **Preconditions:** USB scanner connected; sale with two products.
- **Steps:**
  1. Click "Vaciar venta".
  2. Without touching anything else, scan another existing product.
  3. Repeat after moving the focus to the red button with Tab.
- **Expected:** the sale is never emptied by a scan, and no scanned product is lost without notice. F2 suggests this will fail.

### M2. Physical scanner right after closing the modal

- **Preconditions:** USB scanner connected; sale with one product.
- **Steps:**
  1. Click "Vaciar venta", confirm with a single click and scan a product as fast as possible, while the modal is still closing.
  2. Repeat, closing with "Cancelar" and with Escape.
- **Expected:** the full code reaches "Producto" and the product is added, with no missing digits.

### M3. Double click with a real mouse

- **Preconditions:** the shop's Windows laptop with its usual double click speed; sale with one product.
- **Steps:**
  1. Double click "Vaciar venta", at normal speed and slowly.
  2. With the modal open, double click the red button, then scan a product.
- **Expected:** the modal stays open in step 1; in step 2 the sale is emptied once and the scan enters "Producto". F3 and F4 suggest this will fail.

### M4. Server stopped while emptying the sale

- **Preconditions:** sale with two products, payment and note.
- **Steps:**
  1. Stop the server.
  2. Click "Vaciar venta" and confirm.
  3. Start the server, scan a product and save.
- **Expected:** the sale is emptied, or a clear message in Spanish says why not. The sale saved afterwards contains only the new product.

### M5. F5 or closing the browser with a sale in progress

- **Preconditions:** sale with two products and the modal open. The F5 key did not reload the page in the test tool, so it was only tested by loading the address again.
- **Steps:**
  1. Press F5.
  2. Prepare the sale again and close the tab, then the whole browser.
- **Expected:** a warning before losing the sale, or the sale still there on return.

## Resolution

To be filled in by the developer after triage.

| Finding | Decision (fixed / ticket / discarded) | Ticket or reason |
| --- | --- | --- |
| F1 | ticket | Out of this ticket's scope and older than it: same as F6 of the #31 QA report (`MKA-31-sale-form.md`) and F1 of the #20 one, already in [#34 Do not lose a sale in progress when leaving the page](https://github.com/javier0097/MarketApp/issues/34) |
| F2 | discarded | The scanner sends no Enter today, so a scan cannot press the buttons of the modal. The product is not added, but it is missing from the list on screen, so it is noticed before saving. If the scanner is set to send Enter one day, the focus starts on "Cancelar", so a scan closes the modal and keeps the sale; emptying it would need moving to the red button first |
| F3 | discarded | The user sees the modal close and the sale still there, so it is evident that nothing was emptied. No data is lost, and a single click opens it again |
| F4 | discarded | It only happens with a double click: with a single one the cursor returns to "Producto", as the ticket asks. The user notices because the scanned product does not appear in the list, and one click on "Producto" is enough to go on |
| F5 | discarded | Same as F4 and F7 of the #31 QA report (`MKA-31-sale-form.md`): the text left in the field is visible, also in the message that says no product matches, and it is easy to clear |
| F6 | discarded | Decided in F5 of the #31 QA report (`MKA-31-sale-form.md`): removing the last product leaves the screen as a new sale. Only one product, the payment and the note are lost, which are quick to enter again |
| F7 | discarded | Not caused by this change: the modal itself looks fine at that width. The list reads well at 1366 px, and the owners are not expected to use the app at 200% zoom or on half the screen |
| F8 | fixed | When there are more units than products, the modal now shows both: "Se quitará 1 producto (2 unidades)." The part about the payment and the note is discarded: the ticket asks to always mention them, and when they are empty nothing is lost |
| F9 | discarded | Decided in the ticket: the date is kept after emptying the sale. When it is not today, the screen already says so in bold |

## Manual test results

To be filled in by the developer after running the manual test cases.

| Case | Result (passed / failed / not run) | Decision (fixed / ticket / discarded) | Notes, ticket or reason |
| --- | --- | --- | --- |
| M1 | not run | discarded | Same case as F2: the scanner sends no Enter today, so a scan cannot press the buttons of the modal, and the missing product is noticed in the list |
| M2 | passed | | Simulated in the browser, not run with the physical scanner: a 13-digit code entered right after closing the modal, with 0 to 5 ms between characters, 30 times each with "Vaciar venta", "Cancelar" and Esc. No digit was lost and the product was always added |
| M3 | not run | discarded | Same cases as F3 (double click on the button that opens the modal) and F4 (double click inside it) |
| M4 | passed | | Simulated in the browser with a temporary database: with the server stopped the sale was emptied with no error, because emptying does not use the server. After starting it again, the saved sale had only the new product, with no payment or note from the emptied one |
| M5 | not run | ticket | Same case as F1: [#34 Do not lose a sale in progress when leaving the page](https://github.com/javier0097/MarketApp/issues/34) covers F5 and closing the tab |
