# PharmaTrack - Pharmacy Inventory Management

An ASP.NET Core 8 MVC web application (C#, Entity Framework Core, SQLite, ASP.NET Core Identity) that helps a
community pharmacy keep track of its medicines, stock movements, expiry dates and suppliers.

**Real-world problem:** small pharmacies often run on paper or spreadsheets, so they discover stock-outs when a
patient is already at the counter and find expired medicine only during a stock-take. PharmaTrack flags low
stock and expiring/expired medicines automatically, keeps an audit trail of every stock change, and produces
summaries for re-ordering and stock valuation.

Built following the workflow of the course notes (`dotnet new mvc --auth Individual`, EF Core ORM + migrations,
SQLite, scaffolding-style controllers/views, `dotnet ef` commands) by FRESH.

---

## 1. Setup on Linux (same steps as the course notes)

```bash
# .NET SDK and the EF Core tool
sudo apt update
sudo apt install -y dotnet-sdk-8.0
dotnet tool install --global dotnet-ef
echo 'export PATH="$PATH:$HOME/.dotnet/tools"' >> ~/.bashrc && source ~/.bashrc
dotnet ef --version

# optional: to inspect the database
sudo apt install -y sqlite3
```

```bash
cd PharmaTrack

# Create the database (ORM approach: tables are generated from the C# model classes)
dotnet ef migrations add InitialSetup
dotnet ef database update

# Run
dotnet run --launch-profile http        # then open the URL shown, e.g. http://localhost:5xxx
```

On first start the app creates the two roles, two demo accounts and sample inventory
(see `Seed` section in `appsettings.json`).

| Role        | E-mail                       | Password       |
|-------------|------------------------------|----------------|
| Admin       | admin@pharmatrack.local      | `Admin#12345`  |
| Pharmacist  | pharmacist@pharmatrack.local | `Pharma#12345` |

> **Change these passwords** (or set `Seed:AdminPassword` to an empty string to skip demo accounts) before any
> real use. New people can register themselves; they automatically become *Pharmacist*.

If you run `dotnet run` *before* creating a migration, the app falls back to `EnsureCreated()` so it still works.
In that case delete `app.db` before running `dotnet ef database update` later.

### Inspecting the database
```bash
sqlite3 app.db
.tables
.schema Medicines
SELECT Name, QuantityInStock, ReorderLevel FROM Medicines;
.exit
```

### Useful `dotnet ef` commands
| Purpose | Command |
|---|---|
| Create a migration | `dotnet ef migrations add <Name>` |
| Apply migrations | `dotnet ef database update` |
| Undo last migration file | `dotnet ef migrations remove` |
| Delete the database | `dotnet ef database drop` |

---

## 2. Features

| Requirement | Implementation |
|---|---|
| CRUD | Medicines, Categories and Suppliers: full Create / Read / Update / Delete. Stock ledger: Create + Read (insert-only by design). |
| Authentication | ASP.NET Core Identity (registration, login, logout, account management pages). |
| Authorization / roles | **Admin** and **Pharmacist** (`Models/AppRoles.cs`), enforced with `[Authorize(Roles = ...)]` and hidden in the UI. |
| Validation | Data-annotation attributes (server + client side via jQuery validation), extra business rules in controllers (unique SKU, future expiry date, no negative stock, no dispensing expired stock), database `CHECK` constraints. |
| Search / filter | Medicine list: text search (name, generic name, SKU), category, supplier, status (low stock, out of stock, expiring soon, expired), sorting, paging. `ShowSearchForm` / `ShowSearchResults` advanced search as in the course notes. Stock history filter by medicine, type and date range. |
| Reporting | `Reports` page: totals and stock value, stock by category and by supplier, low-stock, expiring and expired lists, movement summary for the last N days; **CSV export** and print view. Dashboard with live counters. |
| Error handling | Try/catch around every save with friendly messages and logging, custom 404/403 page, global exception page, delete protection with explanations. |
| UI | Bootstrap 5 (bundled with the template), responsive tables/forms, consistent navbar with role-aware links, alert messages, pagination. |

### Permissions

| Action | Admin | Pharmacist | Visitor |
|---|:-:|:-:|:-:|
| View dashboard / medicines / reports | yes | yes | no (login page) |
| Add or edit medicines, record stock movements | yes | yes | no |
| Delete a medicine | yes | no | no |
| Add / edit / delete categories and suppliers | yes | view only | no |
| Manage users and roles (`/Users`) | yes | no | no |

---

## 3. Database design

Four application tables plus the standard Identity tables. Full diagram: [`docs/ERD.svg`](docs/ERD.svg) /
[`docs/ERD.png`](docs/ERD.png) / [`docs/ERD.md`](docs/ERD.md) (Mermaid + normalisation notes).

```
Categories 1---N Medicines N---1 Suppliers
                    |1
                    N
            StockTransactions N---1 AspNetUsers
```

* Creation scripts: [`Database/schema.sql`](Database/schema.sql) (plus `sample-data.sql`, `useful-queries.sql`).
  Verified in SQLite; the EF Core model in `Data/ApplicationDbContext.cs` generates the same structure.
* Integrity: primary/foreign keys, unique indexes (SKU, category name, supplier name), `CHECK` constraints
  (quantity >= 0, price > 0, enum values), `RESTRICT` deletes for categories/suppliers that are in use.

### Design decisions
* **Stock changes go through a ledger.** `Medicines.QuantityInStock` is a cached balance; every change is also an
  insert-only `StockTransactions` row (who, when, why) saved together in one transaction. Edit-medicine therefore
  does not change quantity - use *Stock movements*.
* **Movement types** have a fixed direction (Received/Returned add; Dispensed/WrittenOff subtract), so
  quantities are always positive and there is no ambiguous "adjustment".
* **Default role via a custom `UserManager`** (`Services/PharmaUserManager.cs`) so the built-in Identity registration
  page can be used unchanged while every new account still receives a role.
* **Thin controllers, service for calculations**: `Services/InventoryReportService.cs` holds report logic
  (money totals are summed in memory because the SQLite provider cannot `SUM` decimals in SQL).
* **No hard-coded business values**: expiry warning window, page size, default role, report window and demo
  accounts are in `appsettings.json` (`Pharmacy` and `Seed` sections).

---

## 4. Project structure

```
Controllers/   Home, Medicines, Categories, Suppliers, StockTransactions, Reports, Users
Models/        Category, Supplier, Medicine, StockTransaction, AppRoles, PharmacySettings
Models/ViewModels/  filter, list, report and dashboard view models
Data/          ApplicationDbContext (EF Core + Identity), DbInitializer (roles, demo users, sample data)
Services/      InventoryReportService, PharmaUserManager
Views/         Razor views (one folder per controller + Shared layout/partials)
Database/      schema.sql, sample-data.sql, useful-queries.sql
docs/          ERD.svg / ERD.png / ERD.md
```

## 5. Libraries and references (attribution)

* ASP.NET Core 8 MVC, ASP.NET Core Identity and Identity UI, Entity Framework Core + SQLite provider - Microsoft (MIT / Apache-2.0).
* Bootstrap 5, jQuery, jQuery Validation (+ Unobtrusive) - included by the `dotnet new mvc` template.
* Project structure and commands follow the course notes "Creation of a Jokes Web Application" by Shad Sluiter
  (the notes' Jokes example was only used as a pattern; all domain code, database design and features here are original).
* Sample medicine names are generic examples for demonstration only; they are not medical advice.

## 6. Suggested manual test script
1. Register a new user -> you land logged in as *Pharmacist*; `/Users` is denied (access-denied page).
2. Log in as admin -> `/Users`: promote the new user, then back to Pharmacist.
3. Add a category and supplier, then a medicine (try a duplicate SKU, a past expiry date, a negative quantity - each is rejected).
4. Record *Dispensed* more than the stock - rejected; dispense a valid amount - quantity and history update.
5. Filter medicines by *Low stock*, *Expiring soon*, *Expired*; try search and sorting.
6. Open *Reports*, download the CSV, use *Print*.
7. Try to delete a category that still has medicines - blocked with a message. Delete a medicine as admin (confirmation page).
