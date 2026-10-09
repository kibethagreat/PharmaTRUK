# Entity Relationship Diagram

A picture version is in [`ERD.svg`](ERD.svg). The Mermaid source below renders automatically on GitHub / VS Code (Markdown Preview Mermaid Support).

```mermaid
erDiagram
    CATEGORIES ||--o{ MEDICINES : classifies
    SUPPLIERS  ||--o{ MEDICINES : supplies
    MEDICINES  ||--o{ STOCKTRANSACTIONS : "has ledger rows"
    ASPNETUSERS ||--o{ STOCKTRANSACTIONS : records

    CATEGORIES {
        int CategoryId PK
        text Name UK
        text Description
    }
    SUPPLIERS {
        int SupplierId PK
        text Name UK
        text ContactPerson
        text Phone
        text Email
        text Address
    }
    MEDICINES {
        int MedicineId PK
        text Name
        text GenericName
        text Sku UK
        text DosageForm
        text Strength
        int CategoryId FK
        int SupplierId FK
        decimal UnitPrice
        int QuantityInStock
        int ReorderLevel
        date ExpiryDate
        bool RequiresPrescription
        datetime CreatedAtUtc
    }
    STOCKTRANSACTIONS {
        int StockTransactionId PK
        int MedicineId FK
        text Type
        int Quantity
        text Notes
        datetime TransactionDateUtc
        text PerformedByUserId FK
    }
    ASPNETUSERS {
        text Id PK
        text UserName
        text Email
    }
```

## Normalisation notes

* **1NF** - every column holds one atomic value; no repeating groups (stock movements are rows, not a list inside `Medicines`).
* **2NF / 3NF** - category and supplier details live once in `Categories` / `Suppliers` and are referenced by key, so changing a supplier's phone number touches one row. `Medicines` has a single-column surrogate key, so no partial dependencies exist.
* The current stock quantity is stored in `Medicines.QuantityInStock` and every change is also written to `StockTransactions`. This is a deliberate, controlled denormalisation (a cached balance) so that lists and reports do not need to sum the ledger; the app updates both in the same database transaction.

## Integrity rules

| Rule | Where enforced |
|------|----------------|
| SKU, category name, supplier name unique | Unique indexes |
| Quantity >= 0, reorder level >= 0, price > 0, movement quantity > 0 | `CHECK` constraints + validation attributes |
| A category/supplier with medicines cannot be deleted | `ON DELETE RESTRICT` + friendly message |
| Deleting a medicine removes its ledger rows | `ON DELETE CASCADE` (Admin only, confirmation page) |
| A user who recorded stock movements cannot be deleted | `ON DELETE RESTRICT` |
| Enum columns only accept valid values | `CHECK ... IN (...)` in `schema.sql`, enum conversion in EF |
