# QA report: Ver ventas, opening and closing balance (MKA-49)

- **Date:** 2026-12-26
- **URL:** http://localhost:5130/ventas
- **Data that already existed:** 26/12/2026 had 5 sales (#20, #21, #22, #26, #27), "Total vendido: Bs 16,60", "Efectivo: Bs 14,50", "QR: Bs 2,10", "Saldo inicial: Bs 100,00" and "Saldo final: Bs 116,60". 22/12 to 25/12 had no sales and no opening balance (24/12 and 25/12 were seen before I changed them).
- **Data left behind by this session:**
  - Sales #28 (26/12, cash), #29 (25/12, QR) and #30 (23/12, cash), each for 1 "Fideo Lazzaroni 400g", Bs 6,50.
  - Opening balances of Bs 12.345,00 on 24/12 and Bs 4,00 on 25/12. They cannot be removed from the screen (see F6).
  - The opening balance of 26/12 was set back to Bs 100,00.

## Summary

11 findings: 1 High, 5 Medium, 5 Low.

- **F1 (High):** typing `1.500` saves Bs 1,50 without any warning.
- **F2 (Medium):** after "Editar", typing a new amount does nothing, and Enter keeps the old balance.
- **F3 (Medium):** a product code entered in the field can be saved as the balance.
- **F4 (Medium):** "Saldo final" includes QR payments, so it does not match the cash in the drawer. Needs a product decision.
- **F5 (Medium):** with an invalid date in the date field, the balance is saved on the previously shown day.
- **F6 (Medium):** a balance registered by mistake cannot be removed.

Worked as expected:

- The sum was right in every case checked, including cents (0,07 + 23,10 = 23,17) and after new cash and QR sales, also on a past date.
- The balance is kept after reloading, and each date keeps its own.
- Bs 0,00 and the maximum, Bs 99.999,99, are accepted.
- An empty field, or only a comma, shows "Ingrese el saldo inicial."
- An amount that is too high shows "El saldo inicial debe estar entre Bs 0,00 y Bs 99.999,99."
- Double Enter, and double click on "Guardar", save once and cause no trouble.
- The task can be done with the keyboard only (Tab, Enter).
- A day without a balance shows "Saldo inicial: no registrado · Registrar" and no "Saldo final".

## Findings

### F1. Typing an amount with a thousands dot saves a much smaller amount

- **Severity:** High
- **Origin:** `own testing`
- **Relevant data:** 26/12/2026, with an opening balance already registered
- **Steps:**
  1. Open "Ver ventas" and click "Editar".
  2. Select the whole amount (Ctrl+A).
  3. Type `1.500` and press Enter.
- **Expected:** Bs 1.500,00 is saved, or a message explains how to write the amount. The app itself shows amounts with a thousands dot ("Bs 1.234,56"), so users will copy that format.
- **Actual:** The dot turns into a decimal comma and the last digit is ignored: the field shows `1,50`. Enter saves "Saldo inicial: Bs 1,50" and "Saldo final: Bs 18,10", with no warning. Typing `1.234,56` leaves `1,23` in the field. Inserting the same text all at once works: pasting `1.234,56` gives `1234,56`, and `1.500` gives `1500`. So the same text means different amounts depending on how it is entered.

### F2. After "Editar", typing a new amount is ignored and the old balance is kept

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** 26/12/2026 with "Saldo inicial: Bs 100,00"
- **Steps:**
  1. Click "Editar". The cursor is in the field, which shows `100,00`.
  2. Without selecting anything, type `250`.
  3. Press Enter.
- **Expected:** The current amount is selected on opening, so typing replaces it.
- **Actual:** The amount is not selected, and since it already has two decimals the field ignores every digit without a message. Enter closes the field and leaves "Saldo inicial: Bs 100,00". A user typing fast can believe the new balance was saved. To change it, they must first delete or select the old amount.

### F3. A product code entered in the balance field can be saved as money

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** 24/12/2026 without a balance; 25/12/2026 with Bs 80,00. The scanner was simulated by typing the code and Enter (see M1).
- **Steps:**
  1. Choose 24/12/2026 and click "Registrar".
  2. Type `012345678905` and Enter, as a scanner would.
  3. Choose 25/12/2026, click "Editar", select the amount, type `TMV00004` (internal code of "Cebolla kg") and Enter.
- **Expected:** The code is rejected with a message, and nothing is saved.
- **Actual:** Letters and extra digits are dropped silently and the rest is saved: "Saldo inicial: Bs 12.345,00" in the first case and "Saldo inicial: Bs 4,00" in the second. Digits are cut at six, so a code that does not start with 0 should end in the "El saldo inicial debe estar entre..." message (seen with a long row of nines, not with a real code).

### F4. "Saldo final" includes QR payments, so it does not match the cash in the drawer

- **Severity:** Medium (a product decision is needed)
- **Origin:** `own testing`, confirmed by `web research — non-cash payments are excluded from the expected cash`
- **Relevant data:** 25/12/2026 with a balance of Bs 80,00 and a single sale, #29, of Bs 6,50 paid by QR
- **Steps:**
  1. Register a sale paid by QR on a day with an opening balance.
  2. Open that day in "Ver ventas".
- **Expected:** The user can tell what "Saldo final" measures. If it is the cash in the drawer, it should be Bs 80,00, because QR money never enters the drawer.
- **Actual:** "Efectivo: Bs 0,00", "QR: Bs 6,50", "Saldo final: Bs 86,50". Nothing says that QR is included. An owner who counts the drawer against this figure will find Bs 6,50 missing. If the balance is meant to cover cash and bank together, the label should say so.

### F5. With an invalid date in the field, the balance is saved on another day

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** today was 26/12/2026; 25/12/2026 had no balance
- **Steps:**
  1. Choose 25/12/2026.
  2. Change the date to 27/12/2026. "La fecha no puede ser posterior a hoy." appears.
  3. Click "Registrar" in the summary, type `80` and press Enter.
- **Expected:** While the date is invalid, the balance cannot be registered, or the summary is hidden.
- **Actual:** The summary of the previous day stays on screen and still works. The balance is saved on 25/12/2026 while the date field shows 27/12/2026. The only clue is the small text "0 ventas el 25/12/2026".

### F6. A balance registered by mistake cannot be removed

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** 24/12/2026, a day without sales, with a balance registered by mistake
- **Steps:**
  1. Register a balance on the wrong day.
  2. Click "Editar", empty the field and press Enter.
- **Expected:** Some way to return the day to "Saldo inicial: no registrado".
- **Actual:** "Ingrese el saldo inicial." The only way out is to save Bs 0,00, which is not the same: the day then says that it started with Bs 0,00.

### F7. There is no visible way to cancel an edit

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** any day with a balance
- **Steps:**
  1. Click "Editar" and look for a way to leave without saving.
- **Expected:** A "Cancelar" option next to "Guardar".
- **Actual:** Only "Guardar" is shown. Escape does cancel, but nothing says so. Clicking elsewhere leaves the field open.

### F8. Double click on "Editar" seems to do nothing

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** 26/12/2026 with a balance of Bs 99.999,99
- **Steps:**
  1. Double-click "Editar".
- **Expected:** The field opens and stays open.
- **Actual:** The screen ends up as it was, with "Editar" and no field. The likely cause is that the second click lands on "Guardar", which appears in the same place. The balance does not change, but a user who double-clicks out of habit will think the link does not work.

### F9. The minus sign is dropped without a message

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** any day
- **Steps:**
  1. Click "Editar", empty the field and type or paste `-50`.
- **Expected:** A message saying that the balance cannot be negative.
- **Actual:** The field shows `50`, a different amount, with no message. I did not save it.

### F10. An unsaved amount is lost without warning

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** 24/12/2026 and 26/12/2026, both with a balance
- **Steps:**
  1. Click "Editar" and type another amount without saving.
  2. Change the date, reload the page, or open "Ver productos" and use the browser's back button.
- **Expected:** A warning, or some sign that the amount has not been saved.
- **Actual:** The amount is discarded silently. On leaving the field it is formatted (`300` becomes `300,00`), which makes it look accepted although "Saldo final" does not change. After going back, the screen also returns to today's date, not the day being edited.

### F11. The opening balance is not compared with the previous day's closing balance

- **Severity:** Low (possible improvement)
- **Origin:** `web research — the opening amount is checked against the expected one`
- **Relevant data:** 24/12/2026 ended with "Saldo final: Bs 12.345,00"; 25/12/2026 started with "Saldo inicial: Bs 4,00"
- **Steps:**
  1. Look at the closing balance of one day and the opening balance of the next.
- **Expected:** The previous closing balance is offered or shown as a reference when registering the new one.
- **Actual:** Nothing relates the two days. The user has to change the date, remember the amount and type it again, and a typing mistake such as F1 goes unnoticed.

## Manual test cases

### M1. Scanning a product while the balance field is open

- **Preconditions:** USB scanner connected; a day with no opening balance; one product whose barcode starts with 0 and one whose barcode does not.
- **Steps:**
  1. In "Ver ventas", click "Registrar" in the summary.
  2. Scan the product whose code does not start with 0.
  3. Empty the field and scan the one whose code starts with 0.
- **Expected:** No balance is saved in either case, and a message explains why.

### M2. The server stops before saving

- **Preconditions:** MarketApp open in "Ver ventas", on a day with a balance.
- **Steps:**
  1. Click "Editar" and write a different amount.
  2. Stop the server.
  3. Click "Guardar".
  4. Start the server again and click "Guardar" once more.
- **Expected:** At step 3, a clear message in Spanish says that it was not saved, and the typed amount stays in the field. At step 4 it is saved once, and "Saldo final" is updated.

### M3. The browser or the laptop closes in the middle of an edit

- **Preconditions:** A day with a known balance.
- **Steps:**
  1. Click "Editar" and write another amount without saving.
  2. Close the browser, or turn off the laptop.
  3. Open "Ver ventas" again on the same day.
  4. Repeat, this time closing right after pressing Enter.
- **Expected:** At step 3 the previous balance is intact. At step 4 there is either the old or the new amount, never a damaged one, and "Saldo final" matches it.

### M4. The page stays open overnight

- **Preconditions:** "Ver ventas" open on today's date at the end of the day.
- **Steps:**
  1. Leave the page open until the next day, without reloading.
  2. The next morning, register the opening balance without touching the date.
- **Expected:** The balance is saved on the new day, or the screen makes it clear that it still shows the day before.

## Resolution

To be filled in by the developer after triage.

| Finding | Decision (fixed / ticket / discarded) | Ticket or reason |
| --- | --- | --- |
| F1 | discarded | Same as F1 of the #4 QA report (`MKA-4-product-form.md`), F3 of the #18 one, F2 of the #25 one, F3 of the #30 one and F13 of the #31 one: the owners do not usually write a thousands separator, and the field shows the value that stays before saving. Here the saved amount and "Saldo final" are also shown right after, and "Editar" corrects them |
| F2 | fixed | The amount is selected when the field opens, so typing replaces it. Checked with the same steps: "Editar", `250` and Enter save Bs 250,00 |
| F3 | discarded | The 6-digit limit is there for this: a scanned barcode is cut to an amount above the maximum and rejected. Only codes starting with 0 and internal codes get through, and the store's scanner does not send Enter, so the amount stays visible in the field until someone saves it. It also takes a coincidence: the field has to be open, and a product scanned at that moment. If it were saved, the summary shows the amount and "Editar" corrects it |
| F4 | discarded | Decided in [#49](https://github.com/javier0097/MarketApp/issues/49): the owners include QR payments in the *arqueo*, so "Saldo final" is the opening balance plus the total sold. The summary shows the cash and QR amounts apart, so the cash expected in the drawer is "Saldo inicial" plus "Efectivo" |
| F5 | fixed | Worse than reported when the date is typed: "27" goes through day 2 first, so the balance was saved on 02/12/2026, a day that was never chosen. While the date is empty or invalid the summary still shows the balance, but without "Editar" or "Registrar", and an open edit is closed. The screen still keeps the last valid date, as decided in F7 of the #23 QA report (`MKA-23-inventory-movements-list.md`) and F10 of the #35 one: showing it is harmless, saving on it is not |
| F6 | discarded | Saving Bs 0,00 solves it: "Saldo final" is then equal to the total sold, as if the day had no opening balance. A wrong amount is corrected with "Editar", and no other day, sale or stock is affected. F5, the easiest way to save on a wrong day, is fixed |
| F7 | discarded | Chosen on purpose: the edit is one line of the summary, and a second button next to "Guardar" made it too bulky for a single value. Escape cancels, "Guardar" without changes keeps the same amount, and changing the date or reloading discards what was typed |
| F8 | discarded | It causes no harm: the second click saves the same amount. The field opening and closing is easy to notice, so the user learns that one click is enough |
| F9 | discarded | Same as F13 of the #4 QA report (`MKA-4-product-form.md`), F3 of the #25 one and F1 of the #31 one: an opening balance is never negative, so the field does not accept the minus sign, and the value left is visible before saving |
| F10 | discarded | Same as F1 of the #20 QA report (`MKA-20-left-menu.md`): only a sale in progress is worth protecting, and here a single number is typed again. Until it is saved, the field stays open next to "Guardar" and "Saldo final" does not change. Going back to today's date is F4 of the #35 one (`MKA-35-sale-list.md`) |
| F11 | discarded | Decided in [#49](https://github.com/javier0097/MarketApp/issues/49): the opening balance is typed by hand each day, not taken from the day before. The two would rarely match: "Saldo final" includes QR payments, which are not in the drawer, and the app does not record the money taken out at closing |

## Manual test results

To be filled in by the developer after running the manual test cases.

| Case | Result (passed / failed / not run) | Decision (fixed / ticket / discarded) | Notes, ticket or reason |
| --- | --- | --- | --- |
| M1 | passed | | Simulated in the browser, without the physical scanner: the code typed digit by digit with no Enter, as the store's scanner sends it. Neither code was saved on its own. `7790400000023` was cut to `779040`, and saving it showed "El saldo inicial debe estar entre Bs 0,00 y Bs 99.999,99." `036000291452` was cut to `036000`, which is under the maximum: saving it is F3, discarded |
| M2 | passed | | Simulated with a test server and database. With the server stopped, "Guardar" showed "No se pudo conectar con el sistema. Verifique que el servidor esté iniciado." and kept the typed amount. After starting it again, the second "Guardar" saved it once and "Saldo final" was updated |
| M3 | not run | discarded | Already checked: closing the browser and killing the server passed in M4 of the #25 QA report (`MKA-25-inbound-edit.md`) and M5 of the #31 one (`MKA-31-sale-form.md`). An unsaved amount only lives in the tab, and saving writes a single row, so it is saved whole or not at all |
| M4 | passed | discarded | Simulated by moving the browser clock. The page keeps the day before, so the new day's balance replaces that day's, and the old amount is only left in the logs. The screen makes it clear before saving: the date is in the field and in the summary, next to that day's sales and its balance with "Editar", while a new day says "no registrado" and "Registrar". Keeping the previous day was already accepted in M3 of the #23 QA report (`MKA-23-inventory-movements-list.md`) and M1 of the #35 one (`MKA-35-sale-list.md`) |
