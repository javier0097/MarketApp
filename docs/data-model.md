# Data model

The entities live in `backend/MarketApp.Api/Entities/`, the enums in `Enums/`
and the mapping in `Data/MarketAppDbContext.cs`.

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
| `SaleId` | `int?` | Foreign key to `Sale`, indexed. Only on the outbounds of a sale |
| `SplitFromMovementId` | `int?` | Foreign key to another `InventoryMovement`, unique. Only on the inbound of a split: the outbound of the packages that were opened |
| `Type` | `MovementType` | `Inbound = 1`, `Outbound = 2`, stored as an integer |
| `Quantity` | `int` | Units, always greater than 0 |
| `Amount` | `int` | Thousandths of a boliviano, never negative. Cost on inbound, income on the outbound of a sale, cost on the outbound of a split, `0` when no money was involved |
| `MovementDate` | `DateOnly` | Calendar date, no time. When it happened; the user can edit it |
| `CreatedAt` | `DateTime` | UTC. When it was entered |
| `UpdatedAt` | `DateTime` | UTC. When it was last edited or voided; equal to `CreatedAt` until then |
| `CreatedById` | `int?` | Null until authentication exists |
| `Note` | `string?` | |
| `IsVoided` | `bool` | `true` when the movement was cancelled |
| `VoidReason` | `string?` | Not used: voiding a sale asks for no reason |

## Sale

| Field | Type | Notes |
| --- | --- | --- |
| `Id` | `int` | Auto-increment |
| `PaymentMethod` | `PaymentMethod?` | `Cash = 1`, `Qr = 2`, stored as an integer. Null only on the sales recorded before this table existed |
| `PaidAmount` | `int?` | Thousandths of a boliviano. What the customer handed over in cash. Null with QR, or when it was left empty |
| `Note` | `string?` | For cases such as a mixed payment |

## OpeningBalance

| Field | Type | Notes |
| --- | --- | --- |
| `Id` | `int` | Auto-increment |
| `Date` | `DateOnly` | Calendar date, no time. Unique: one opening balance per day |
| `Amount` | `int` | Thousandths of a boliviano, never negative. The money in the drawer when the day starts |
| `CreatedAt` | `DateTime` | UTC. When it was entered |
| `UpdatedAt` | `DateTime` | UTC. When it was last corrected; equal to `CreatedAt` until then |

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

**A sale is made of its outbounds.** One outbound per product, all with the
sale's date. The products, the total and the date are read from them, so a
sale can never disagree with the stock or the income it produced.

**Each subtotal is rounded to Bs 0,10**, the smallest coin, half up and at
least Bs 0,10. Rounding only the total would leave outbounds that do not add
up to what was charged.

**The unit price of a sale is not stored.** `Amount` keeps what was charged,
so a later price change does not alter past sales. `Amount / Quantity` gives
the unit price, exact when the price is a multiple of Bs 0,10 and approximate
otherwise, because of the rounding.

**The amount paid is optional and only for cash.** It is stored as entered
and never below the total; the change is calculated from it. A QR payment is
always for the exact total.

**A sale can leave the stock negative.** The product is already in the
customer's hands, so what is wrong is the recorded stock, and refusing the
sale would lose the record of it.

**A sale can be voided, but not edited.** Voiding marks all its outbounds as
voided in one save, so a sale is never left partly voided, and its products
return to the stock. `Sale` stores nothing about it: a sale is voided when its
outbounds are. Voided sales stay in the lists as a record, but count in no
total, including the closing balance of their day. No reason is asked for, and
a void cannot be undone: a sale voided by mistake is recorded again. Only sales
can be voided, not inbounds or splits.

**The closing balance of a day is not stored.** It is the opening balance plus
the total sold that day, so it always matches the sales. It is not calculated
from the cash and QR amounts, which leave out the sales without a recorded
payment method. A day with no opening balance recorded has no closing balance:
taking it as zero would show a wrong figure that looks right.

**A split is two linked movements.** Opening packages to sell their units,
which are another product, records an outbound of the packages and an inbound
of the units. The inbound points to the outbound, so there is no separate
table for splits. Like a sale, it can leave the stock negative.

**Both movements of a split carry the cost of the packages**, taken from their
last inbound that is not voided and rounded to the thousandth; `0` if they
never had one. No money comes in or goes out, so income reports must count
only the outbounds of sales, and purchase reports must leave out the inbounds
of splits, or the same packages would be counted twice.

**The inbound of a split cannot be edited**, because it would no longer match
the outbound of its packages.

**Quantity is always positive.** Whether it adds or subtracts stock is given
by `Type`, so a sign can never be wrong.

**Two dates per movement.** `MovementDate` is when it happened and can be
edited, so movements written on paper while the app was unavailable can be
loaded later. `CreatedAt` is when it was entered.

**Nothing is deleted.** Products are deactivated with `IsActive`, and
movements are voided with `IsVoided`. The database backs this up: deleting a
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
