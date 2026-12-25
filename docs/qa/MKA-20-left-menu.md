# QA report: Left menu

- **Date:** 2026-12-25
- **URL:** http://localhost:5130 (the menu is on every screen)
- **Data that already existed:** 114 products, among them `QA40 Chicle unidad` (`7790400000030`, stock 10.107) and
  `QA40 Chicle caja 100` (`7790400000023`, stock 1); 17 movements and no sales registered on 25/12/2026.
- **Data created in this session:** one product, `MKA20 Guardar y salir` (`7790200000018`, Bs 1,50). No sales or
  movements were saved.
- **Window:** 1366×650, as on a laptop. Zoom was simulated with smaller windows: 1093×520 (125 %), 911×433 (150 %) and
  683×300 (about 200 %). The scanner was simulated by typing the code followed by Enter.

## Summary

4 findings: 1 High, 1 Medium, 2 Low.

- **F1 (High):** a click on the menu discards a sale or a half-filled form without any warning.
- **F2 (Medium):** outside this screen, scanning a product in `Ingresar mercadería` immediately shows two errors.
- **F3 (Low):** a mistyped address opens `Registrar producto` with no message and nothing highlighted in the menu.
- **F4 (Low):** at 150 % zoom, `Ver movimientos` scrolls sideways and takes the menu out of view.

What worked:

- The seven options open the right screen; menu text, heading and browser tab title match.
- The current screen is highlighted, also on `Editar producto` (`Ver productos`) and after the browser's back button.
- The menu stays in view at the bottom of the 114-product list.
- Tab, Shift+Tab and Enter work, with a visible focus frame and in the right order.
- A double click on an option opens the screen normally.
- Clicking the menu about half a second after saving a product did not lose the product.
- In a very low window the menu has its own scroll bar, and the option reached with the keyboard scrolls into view.

## Findings

### F1. Clicking the menu discards unsaved work without warning

- **Severity:** High
- **Origin:** `own testing`
- **Relevant data:** products `7790400000030` and `7790400000023`
- **Steps:**
  1. Open `Registrar venta` from the menu.
  2. Scan `7790400000030` and `7790400000023`. The sale shows both products and `Total: Bs 20,30`.
  3. Click `Ver productos` in the menu, for example to check a price.
  4. Go back to `Registrar venta`, with the menu or with the browser's back button.
- **Expected:** a warning before leaving with an unsaved sale, or the sale still there on return.
- **Actual:** the screen changes at once, with no message. On return the sale is empty: `Escanee o busque un producto
  para agregarlo a la venta.` Every product has to be scanned again.
- **Variations, all without a warning:**
  - Clicking `Registrar venta` while already on that screen also empties the sale.
  - With the keyboard focus on a menu option, typing `77` and Enter activated the option and emptied the sale. A scan
    ends in Enter too, so it should do the same (see M1).
  - `Registrar producto` (name and price), `Ingresar mercadería` (all fields) and `Fraccionar paquete` (`Unidades por
    paquete`) come back empty.
  - `Editar producto`: a changed name is discarded when leaving through `Ver productos`.
- **Note:** `Vaciar venta` does not ask for confirmation either, but its name says what it does. A menu option does not
  suggest that the sale will be lost.

### F2. Outside this screen, `Ingresar mercadería`: scanning a product immediately shows two errors

- **Severity:** Medium
- **Origin:** `own testing`
- **Relevant data:** existing product `7790400000030`
- **Steps:**
  1. Open `Ingresar mercadería` from the menu.
  2. In `Producto`, type `7790400000030` and press Enter, as the scanner does.
- **Expected:** the product is chosen and the cursor moves to `Cantidad`, with no errors, because the user has not
  reached those fields yet.
- **Actual:** the product is chosen and the cursor moves to `Cantidad`, but two fields turn red: `Ingrese la cantidad de
  unidades del lote.` and `Ingrese el costo total del lote.` It looks as if the scan failed, and it would happen with
  every product when loading many.
- **Variations:** it happened 3 out of 3 times, also when waiting 2 seconds before Enter. Searching by name (`chicle
  unidad`) and pressing Enter chooses the same product without errors.

### F3. A mistyped address opens `Registrar producto` without saying so

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** none
- **Steps:**
  1. Type `http://localhost:5130/venta` in the address bar. `/producto` and `/ventas/` (with a final slash) do the same.
- **Expected:** a message that the page does not exist, or a redirect to a real screen with its option highlighted.
  `/ventas/` should open `Ver ventas`.
- **Actual:** `Registrar producto` appears under the wrong address, with no message, and no menu option is highlighted.
  It matters little now that there is a menu, but the owners used addresses until now and may have saved some.

### F4. At 150 % zoom, `Ver movimientos` scrolls sideways and the menu goes out of view

- **Severity:** Low
- **Origin:** `own testing`
- **Relevant data:** the 17 movements of 25/12/2026
- **Steps:**
  1. Use a 911×433 window (a 1366-pixel laptop at 150 % zoom).
  2. Open `Ver movimientos` from the menu.
  3. Scroll right to see `Costo unitario` and `Nota`.
- **Expected:** the menu stays in view, as it does when scrolling down.
- **Actual:** the whole page moves, and only an empty strip of the menu remains, with no option names. The user has to
  scroll back to change screens. At 125 % everything fits. At 150 %, `Ver productos` and `Registrar venta` also fit.

## Web research

Scenarios searched: side menu test cases and warnings about unsaved changes. Those that apply here:

| Scenario | Result |
| --- | --- |
| Leaving a form with unsaved changes through a link, the back button or the current option | Already covered, F1 |
| Current option highlighted on inner screens and after going back | Correct |
| Menu taller than the window; focused option scrolls into view | Correct |
| Logical focus order and visible focus | Correct |

Discarded: mobile drawers, collapsible submenus and multi-step forms, which this app does not have.

Sources: [Agriculture Design System, warn before leaving](https://design-system.agriculture.gov.au/patterns/warn-before-leaving),
[Cloudscape, unsaved changes](https://cloudscape.design/patterns/general/unsaved-changes/),
[Drupal, navigation issue](https://www.drupal.org/node/3391723),
[Eufemia, sidebar menu](https://unpkg.com/@dnb/eufemia@11.19.2/docs/web/extensions/sidebar-menu.md),
[GitLab, navigation accessibility review](https://gitlab.com/gitlab-org/gitlab/-/issues/424214).

## Manual test cases

### M1. Scanning with the real scanner while a menu option has the focus

- **Preconditions:** physical scanner connected; `Registrar venta` open with two products in the sale.
- **Steps:**
  1. Press Shift+Tab until a menu option has the focus frame.
  2. Scan a product.
- **Expected:** the sale is not lost: the app stays on the screen or warns before leaving.

### M2. Using the menu with the server stopped

- **Preconditions:** the app open on `Ver productos`.
- **Steps:**
  1. Stop the server.
  2. Click `Registrar venta` in the menu.
  3. Start the server again and click the menu again, or reload the page.
- **Expected:** a clear message in Spanish saying what to do, and the menu works again once the server is back.

### M3. Clicking the menu while a save is still in progress

- **Preconditions:** the server slowed down so that saving takes several seconds; a sale ready to save.
- **Steps:**
  1. Click `Guardar venta` and, before it finishes, click `Ver ventas` in the menu.
  2. Check `Ver ventas` and the stock of the products.
- **Expected:** the sale is saved exactly once, or the user is told that it was not saved.

## Resolution

To be filled in by the developer after triage.

| Finding | Decision (fixed / ticket / discarded) | Ticket or reason |
| --- | --- | --- |
| F1 | ticket | [#34 Do not lose a sale in progress when leaving the page](https://github.com/javier0097/MarketApp/issues/34), which now includes the menu. The other forms are discarded, as F7 in MKA-15, F19 in MKA-18 and F6 in MKA-25: leaving by accident loses at most one entry, which is little data to type again |
| F2 | discarded | Same as F5 of the #18 QA report (`MKA-18-stock-form.md`) and F9 of the #40 one: nothing wrong is saved, the errors only point at the fields still empty, and the scanner sends no Enter today |
| F3 | ticket | [#16 Show a not-found page for unknown URLs](https://github.com/javier0097/MarketApp/issues/16) |
| F4 | discarded | Everything fits up to 125 %, and at 150 % only this screen scrolls sideways: scrolling back shows the menu again and nothing is lost. Scrolling only the table would leave its bar at the end of the list, far away on a day with many movements |

## Manual test results

To be filled in by the developer after running the manual test cases.

| Case | Result (passed / failed / not run) | Decision (fixed / ticket / discarded) | Notes, ticket or reason |
| --- | --- | --- | --- |
| M1 | passed | | Simulated with the keyboard, not with the real scanner, which sends no Enter today: the sale stays as it was, but the scanned product is not added and has to be scanned again. With an Enter at the end, the focused option opens and the sale is lost, which is F1: [#34 Do not lose a sale in progress when leaving the page](https://github.com/javier0097/MarketApp/issues/34) |
| M2 | failed | discarded | Simulated by stopping a test server. No message from the app appears, because the same server delivers the pages, as accepted in M4 of the #11 QA report (`MKA-11-product-list.md`) and M3 of the #25 one (`MKA-25-inbound-edit.md`). Once the server is back, the screen loads and the menu works again |
| M3 | passed | | Simulated with a test database locked for several seconds, so the save was still in progress when `Ver ventas` was opened. The sale was recorded once and the stock went down once. The list did not show the sale until it was reloaded, but a normal save is almost immediate |
