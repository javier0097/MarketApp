# CLAUDE.md

Project context for Claude Code. Read this before working on any task.

## What this is

Inventory and finance management for a small family-owned grocery store
(micromercado). Single developer, ~6 hours per week.

**Where it runs:** locally on one Windows laptop (i7 8th gen, 8 GB RAM, HDD).
The backend runs as a background process on that machine; the UI opens in a
browser at `localhost`. No cloud, no remote access.

**Who uses it:** 2-3 people — the owners, non-technical but comfortable with
business software. Not developers.

**What this means for design decisions:**

- No real concurrency. One writer at a time is fine.
- Modest hardware: avoid anything that adds background services or heavy
  startup cost.
- No multi-tenancy, no public users, no SEO.
- Keep it simple. This is a small internal app, not a platform.

**Scope:** set by the tickets on the project board. Build what the current
ticket asks for and nothing ahead of it; features without a ticket (point of
sale, editing, auth, reports, finances…) wait for their own.

## Stack

| Layer | Choice |
| --- | --- |
| Frontend | React + TypeScript + Vite, Mantine |
| Backend | ASP.NET Core (.NET 10), controllers (not minimal APIs) |
| Data | SQLite via EF Core |

One process in production: ASP.NET Core serves both the API and the compiled
React build. One port. Published as a self-contained executable that runs as a
Windows service.

**Deliberately not used:** Next.js (no SSR/SEO need), Electron, SQL Server or
PostgreSQL (they run background services), the Visual Studio React template
(`.esproj`).

## Structure

```
/
├── backend/
│   ├── MarketApp.Api/
│   ├── MarketApp.Api.Tests/
│   └── MarketApp.slnx
├── frontend/              # Vite project, own conventions
├── docs/
├── scripts/               # start the testing agents and the QA app
└── README.md
```

Backend uses a flat layout: each project sits next to the solution file, no
`src/` or `tests/` folders — with one or two projects they add nesting without
benefit. Frontend follows Vite conventions — tests live next to components,
not in a separate folder.

## Conventions

### Language

Code, comments, commits, PRs, issues and internal docs in **English**.
Everything the user sees — labels, buttons, messages — in **Spanish**.

UI strings are written inline in the components. No translation file or i18n
library: the app has a single language and no plans for another. Users are
addressed formally (usted). Same concept must be worded the same way across
every screen.

### API

- All routes prefixed with `/api`. This is what makes the Vite dev proxy and
  the SPA fallback work.
- REST with controllers. Plural resource names.
- Business operations are not forced into CRUD shape. Recording an inventory
  movement is an operation, not an insert.

### Backend architecture

- Controllers receive and respond. Services hold the business logic and use
  `MarketAppDbContext` directly.
- Every service has an interface in `Services/Interfaces/` (`IProductService`), and
  controllers and other services depend on the interface, so a service can be
  replaced by a fake when testing the services that use it.
- No repository layer and no custom Unit of Work: the `DbContext` already is
  both, and the app will not switch ORM. No interfaces over data access:
  services are tested against SQLite in memory, the same engine as production.
- A query becomes an extension method on `IQueryable<T>` in `Queries/` (one
  file per entity, e.g. `ProductQueries.cs`) when it is used in more than one
  place, or when it is so long that the service method no longer reads
  clearly. Short queries stay inline in the service. "Used in more than one
  place" means a whole query or several chained steps (filters, ordering,
  projection); a single repeated step, such as the projection to a response
  DTO, stays inline. The one exception is a business rule that several
  queries apply, such as what a movement adds to the stock: it is defined
  once in the entity's `Queries/` file as an `Expression`, even when it is a
  single step, because EF has to translate it into SQL. A projection or
  mapping is not a business rule.
- Types carry a suffix that says what they are, set by their folder:
  `Controllers/` → `Controller`, `Services/` → `Service`,
  `Services/Interfaces/` → `I…Service`, `Helpers/` → `Helper`, `Queries/` →
  `Queries`, `Exceptions/` → `Exception`, `Handlers/` → `Handler`,
  `Dtos/Requests/` → `Request`, `Dtos/Responses/` → `Response`. Lint enforces
  it (IDE1006 rules in `.editorconfig`). Entities and enums have no suffix:
  `Product` is the product itself, and .NET discourages an `Enum` suffix.
- `SaveChangesAsync()` is called once per operation, in the service method an
  endpoint calls. Reusable logic lives in methods that change data without
  saving; an operation never calls another operation.

### Frontend structure

What a file is comes from React conventions and its folder:

| What | Recognized by | Example |
| --- | --- | --- |
| Screens and their components | one folder per area | `products/ProductForm.tsx` |
| Component used by more than one area | `components/` | `components/ProductPicker.tsx` |
| Component | PascalCase, `.tsx` | `ProductForm.tsx` |
| Hook | `use` prefix | `useNextInternalCode.ts` |
| API calls | `api/`, one file per resource | `api/products.ts` |
| Utility functions | `lib/` | `lib/money.ts` |

### Money and quantities

Money is stored as **integer thousandths of a boliviano**, never floating
point — SQLite has no native decimal type and rounding errors in a finance
app are silent and cumulative. Thousandths rather than cents because some
products are sold by the gram, at prices such as Bs 0,042. Convert only at
the display boundary, through a single helper. Never let a raw integer travel
through the code without it being clear whether it is currency or units.

Money is shown with two decimals, or three when the third is not zero. Only
sale prices and unit costs can have a third decimal; amounts that are typed
or charged never do.

An `int` holds up to about Bs 2,1 million in thousandths: a sum over many
movements goes into a `long`.

Quantities are integers too (everything is sold by unit for now).

Round as late as possible — only when a number is shown or charged.

### Errors

Validation errors use ASP.NET's standard format (`400` with an `errors` object
grouped by field), and each message is the Spanish text the user sees. The
frontend shows it next to its field; it keeps no message dictionary.

```json
{ "errors": { "code": ["Ya existe un producto con este código."] } }
```

Keys are the JSON property names (`salePrice`), the same ones the frontend
sends, so a field is spelled the same way everywhere in the frontend.

The frontend does not validate. The one exception is the quantity of a sale
line, marked in red as soon as it is left empty or at 0, because more products
may be added before saving.

Rules and their messages live together: attributes on the request DTOs.
Rules that need the database (such as a duplicate code) live in the services,
which throw `FieldValidationException(field, message)`;
`GlobalExceptionHandler` turns it into the same format, so
controllers never check for errors. One message per specific cause: never a generic "something
went wrong" for a validation error.

Exceptions and logs stay in English. Unexpected failures get a generic message
plus an incident reference that appears in the logs.

### Dates

Two kinds, stored differently:

- **Instants** (`CreatedAt`, `UpdatedAt`): stored in **UTC**, converted at
  display time. Set explicitly in the services with `DateTime.UtcNow`, so it
  is visible where they come from. `UpdatedAt` equals `CreatedAt` on insert.
- **Calendar dates** (`MovementDate`, when a movement happened): stored as a
  `DateOnly` without time and never converted, since they are not an instant.

### UI

Mantine with a custom theme, configured before building screens (font,
primary color, tinted neutrals, spacing scale on a 4/8 rhythm).

The users are in their mid-50s and worked in banking — they handle dense
information fine. The goal is not accessibility for the elderly; it is that
processes are easy to follow and easy to re-derive after weeks without using
them.

- Menu named after tasks, not tables ("Ingresar mercadería", not "Movimientos").
- Use vocabulary they already know from banking: movimiento, saldo, arqueo,
  comprobante.
- Multi-step processes shown as numbered steps with a summary before
  confirming.
- Show the consequence before confirming, with concrete values.
- A confirmation modal (`ConfirmModal`) is only for actions that lose or undo
  work. Saving never asks for confirmation: the form already shows what will
  be saved.
- Empty states explain what goes there and what to do next — they are the
  first-time manual.
- Never an icon-only button, except the X that clears a search box. Never an
  action that only appears on hover.
- Field labels above the input, always visible. Never placeholder-as-label.
- Errors in plain Spanish, next to the problem, not in a toast that fades.
- Consistent placement across screens — users learn by position.
- Product creation must be fast to type: keyboard only, Enter saves and keeps
  focus ready for the next one, no modals. Hundreds of items get loaded this
  way.

### Testing

- Calculation logic gets unit tests from day one — it does not depend on the
  UI, barely changes, and is the most expensive thing to get wrong.
- End-to-end tests only once a flow has stopped changing.
- No coverage targets. Effort proportional to damage: money and stock are high
  risk, cosmetic issues are not.
- Bugs come back as tests: when fixing a bug, add the test that would have
  caught it.
- Manual testing attacks the app, not just the happy path: empty fields,
  negative numbers, odd decimals, very long text, double clicks, closing
  halfway, no connection, duplicate data.
- Test data must be realistic in shape and volume: three products hide what
  three hundred show.
- Tests and QA are done by the test-writer and qa-tester agents, in sessions
  of their own that cannot see the code (`docs/development.md`, "Testing
  agents"). A session that builds a feature does not write its tests.
  The only exception is a small change whose expected values all come from a
  rule the developer stated (a new limit, a changed message), never from the
  code: the session may update those tests only when the developer asks for it
  or approves it for that specific change, after confirming the boundary values
  it will test. It is never the session's own decision.
- A specification for the test-writer names the functions the one under test
  relies on, and whether they have tests of their own: the agent cannot see
  the code. Each behavior is tested once, in the lowest function that shows
  it. The functions above test only what they add, plus the minimum that
  shows they pass values through correctly. When the lowest function is so
  simple that the one above must repeat its cases anyway, its cases go only
  in the one above.

### Git

- `master` and `develop` are protected against deletion and force push.
- Work branches come from `develop`.
- Always a PR, never a direct push to a protected branch.
- Reference the issue in the PR (`closes #12`).
- Small PRs. A 200-line diff gets reviewed; a 2000-line one gets rubber-stamped.

## Data model

Decisions that are not obvious from the code:

- **Stock is not stored.** It is derived by summing movements. Same for cost.
  Single source of truth; a diff can always be audited.
- **`Product.Code` is unique and required.** Barcodes and internal codes
  share one column. Products without a barcode get an internal code
  (`TMV00001`): the form asks the backend for the next one, shows it and sends
  it. Barcodes are digits only, so a letter prefix can never collide with one;
  `TMV` (Toma&Ve) has no letters that look like digits, and there is no
  hyphen because scanners configured for another keyboard layout type it
  wrong. A `TMV` code is only accepted if it is exactly the next one.
- **`InventoryMovement.Amount`** is generic — cost on inbound, income on
  the outbound of a sale, cost on the outbound of a split. Not nullable; `0`
  means no money was involved.
- **A sale is made of its outbounds.** `Sale` stores only the payment method,
  the amount paid and the note. Its products, total and date come from the
  outbounds that point to it (`SaleId`).
- **Each subtotal of a sale is rounded to Bs 0,10**, half up and at least
  Bs 0,10. The total is never rounded on its own, so the outbounds always add
  up to what was charged.
- **A sale can leave the stock negative.** The screen shows it in red but
  does not block it: the product is already in the customer's hands, so what
  is wrong is the recorded stock.
- **Sales can be voided, but not edited.** A sale is voided whole, by voiding
  all its outbounds in one save; `Sale` stores nothing about it. No reason is
  asked for, and it cannot be undone: a sale voided by mistake is recorded
  again. Voided sales stay in the lists, in gray and crossed out, but count in
  no total.
- **A split (*fraccionamiento*) opens packages to sell their units**, which
  are another product. It is an outbound of the packages and an inbound of the
  units, and the inbound points to the outbound (`SplitFromMovementId`). Both
  carry the same `Amount`, the cost of the packages: no money comes in or goes
  out. Income reports count only the outbounds of sales, and purchase reports
  leave out the inbounds of splits. The inbound of a split cannot be edited.
- **Two dates per movement:** when it happened (editable) and when it was
  entered (automatic). Retroactive entry must work — when the app is
  unavailable they write on paper and load it later.
- **Quantity is always positive.** The sign is given by the movement type.
- **Nothing is deleted.** Products are deactivated (`IsActive`), movements are
  voided (`IsVoided`). There is no global query filter: queries that only
  want active products filter `IsActive` explicitly, so a filter never hides
  data silently from a report.
- **User columns are nullable** until auth exists.
- **Ids are auto-increment integers.**

Postponed on purpose: unit of measure, price history, purchase orders, stored
stock field, adjustment movement type.

## How to work here

- **One task at a time.** Do not implement several checklist items in one go.
- **Acceptance criteria are written before coding**, in the ticket's
  "Done when" section. They are the only check against one's own
  interpretation: written afterwards, they describe what the code already
  does. Code is checked against them, never the other way round.
- **Explain the approach before writing code**, especially what each piece of
  configuration does and why. Understanding the integration is an explicit
  goal of this project.
- **Propose the documentation updates a change needs** along with it, and wait
  for confirmation before writing them.
- Prefer small, reviewable changes.
- Do not add libraries, abstractions or layers that the current scope does not
  need.

## Commands

```bash
# Backend
dotnet run --project backend/MarketApp.Api

# Frontend (dev)
npm run dev --prefix frontend

# Tests (dotnet test needs --solution or --project: the repo uses Microsoft.Testing.Platform)
dotnet test --solution backend/MarketApp.slnx
npm test --prefix frontend
```
