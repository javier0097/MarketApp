# Data model

Two tables: `Products` and `InventoryMovements`. The entities live in
`backend/MarketApp.Api/Entities/`, the enum in `Enums/` and the mapping in
`Data/MarketAppDbContext.cs`.

## Product

| Field | Type | Notes |
| --- | --- | --- |
| `Id` | `int` | Auto-increment |
| `Name` | `string` | Required |
| `Code` | `string` | Required, unique. A barcode, or an internal code (`TMV00001`) when the product has none |
| `SalePrice` | `int` | Thousandths of a boliviano |
| `MinStock` | `int` | Units. Below this, the product needs restocking |
| `IsActive` | `bool` | `true` by default. Queries that only want active products filter it explicitly |
| `CreatedAt` / `UpdatedAt` | `DateTime` | UTC |
| `CreatedById` / `UpdatedById` | `int?` | Null until authentication exists |

## InventoryMovement

| Field | Type | Notes |
| --- | --- | --- |
| `Id` | `int` | Auto-increment |
| `ProductId` | `int` | Foreign key to `Product`, indexed |
| `Type` | `MovementType` | `Inbound = 1`, `Outbound = 2`, stored as an integer |
| `Quantity` | `int` | Units, always greater than 0 |
| `Amount` | `int` | Thousandths of a boliviano, never negative. Cost on inbound, income on outbound, `0` when no money was involved |
| `MovementDate` | `DateOnly` | Calendar date, no time. When it happened; the user can edit it |
| `CreatedAt` | `DateTime` | UTC. When it was entered |
| `CreatedById` | `int?` | Null until authentication exists |
| `Note` | `string?` | |
| `IsVoided` | `bool` | `true` when the movement was cancelled |
| `VoidReason` | `string?` | Why it was voided |

## Decisions

**Stock and cost are not stored.** They are calculated by adding up the
movements that are not voided. There is a single source of truth, and any
figure can be traced back to the movements behind it.

**Money is stored as integer thousandths of a boliviano.** SQLite has no
decimal type, and floating point rounding errors in a finance app are silent
and add up over time. Thousandths rather than cents because some products are
sold by the gram, at prices such as Bs 0,042. Amounts are converted to
currency only when shown, with a third decimal only when it is not zero. A sum
over many movements can pass the `int` limit (about Bs 2,1 million), so it
goes into a `long`.

**Internal codes are `TMV` plus five digits** (`TMV00001`, `TMV00002`, ...).
Barcodes (EAN, UPC, GTIN) are digits only, so a letter prefix can never
collide with one. `TMV` stands for Toma&Ve and has no letters that look like
digits (O, I, L, S, B, Z). There is no hyphen: a scanner configured for a
different keyboard layout than the computer types it as another character.
The fixed width keeps alphabetical order equal to numeric order, which is how
the next code is found. A `TMV` code is only accepted if it is exactly the next
one, so a hand-typed one cannot break the sequence.

**Quantity is always positive.** Whether it adds or subtracts stock is given
by `Type`, so a sign can never be wrong.

**Two dates per movement.** `MovementDate` is when it happened and can be
edited, so movements written on paper while the app was unavailable can be
loaded later. `CreatedAt` is when it was entered.

**Nothing is deleted.** Products are deactivated with `IsActive`, and
movements are voided with a reason. The database backs this up: deleting a
product that has movements is rejected (`ON DELETE RESTRICT`).

**The database rejects invalid values.** Check constraints enforce
`Quantity > 0` and `Amount >= 0`. The API validates first; the constraints
catch whatever slips past it.

**Instants are UTC, calendar dates are not converted.** The services set
instants with `DateTime.UtcNow`. SQLite does not store time zones, so
`UtcDateTimeConverter` marks every `DateTime` read from the database as UTC;
without it, the browser would show the time shifted. `MovementDate` is a
`DateOnly`: a day with no time, which the converter does not touch.

**User columns are nullable** until authentication exists.

**`MovementType` values are explicit** (`1`, `2`) because they are stored as
numbers: reordering the enum must not change what is already saved.

## Database file and migrations

| Environment | Location |
| --- | --- |
| Development | `backend/MarketApp.Api/marketapp.db` |
| Store laptop | `C:\ProgramData\MarketApp\marketapp.db` |

Pending migrations are applied when the app starts (`Data/DatabaseStartup.cs`).
On the store laptop, the database is first backed up to
`C:\ProgramData\MarketApp\backups\`.

## Postponed on purpose

Unit of measure, price history, purchase orders, a stored stock field and an
adjustment movement type.
