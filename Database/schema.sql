-- =====================================================================
--  PharmaTrack - SQLite database creation script
--  Mirrors the schema produced by the EF Core model (Data/ApplicationDbContext.cs).
--  Use it to read / review the design or to build the database by hand (DAO style).
--  The web app itself builds the same tables with:  dotnet ef migrations add InitialSetup
--                                                   dotnet ef database update
--  ASP.NET Core Identity tables (AspNetUsers, AspNetRoles, AspNetUserRoles, ...) are created
--  by the same migration; only AspNetUsers is referenced here.
-- =====================================================================
PRAGMA foreign_keys = ON;

-- ---------- Identity (excerpt: only the columns this script needs) ----------
-- Skip this block if you already ran "dotnet ef database update".
CREATE TABLE IF NOT EXISTS "AspNetUsers" (
    "Id"       TEXT NOT NULL CONSTRAINT "PK_AspNetUsers" PRIMARY KEY,
    "UserName" TEXT NULL,
    "Email"    TEXT NULL
);

-- ---------- 1. Categories ----------
CREATE TABLE "Categories" (
    "CategoryId"  INTEGER NOT NULL CONSTRAINT "PK_Categories" PRIMARY KEY AUTOINCREMENT,
    "Name"        TEXT    NOT NULL CHECK (length("Name") BETWEEN 2 AND 80),
    "Description" TEXT    NULL     CHECK ("Description" IS NULL OR length("Description") <= 250)
);
CREATE UNIQUE INDEX "IX_Categories_Name" ON "Categories" ("Name");

-- ---------- 2. Suppliers ----------
CREATE TABLE "Suppliers" (
    "SupplierId"    INTEGER NOT NULL CONSTRAINT "PK_Suppliers" PRIMARY KEY AUTOINCREMENT,
    "Name"          TEXT    NOT NULL CHECK (length("Name") BETWEEN 2 AND 120),
    "ContactPerson" TEXT    NULL,
    "Phone"         TEXT    NULL,
    "Email"         TEXT    NULL,
    "Address"       TEXT    NULL
);
CREATE UNIQUE INDEX "IX_Suppliers_Name" ON "Suppliers" ("Name");

-- ---------- 3. Medicines (inventory items) ----------
CREATE TABLE "Medicines" (
    "MedicineId"           INTEGER NOT NULL CONSTRAINT "PK_Medicines" PRIMARY KEY AUTOINCREMENT,
    "Name"                 TEXT    NOT NULL CHECK (length("Name") BETWEEN 2 AND 150),
    "GenericName"          TEXT    NULL,
    "Sku"                  TEXT    NOT NULL,
    "DosageForm"           TEXT    NOT NULL
                           CHECK ("DosageForm" IN ('Tablet','Capsule','Syrup','Injection','Cream','Drops','Inhaler','Other')),
    "Strength"             TEXT    NOT NULL,
    "CategoryId"           INTEGER NOT NULL,
    "SupplierId"           INTEGER NOT NULL,
    "UnitPrice"            NUMERIC NOT NULL,
    "QuantityInStock"      INTEGER NOT NULL DEFAULT 0,
    "ReorderLevel"         INTEGER NOT NULL DEFAULT 10,
    "ExpiryDate"           TEXT    NOT NULL,            -- ISO date, e.g. 2027-03-31
    "RequiresPrescription" INTEGER NOT NULL DEFAULT 0 CHECK ("RequiresPrescription" IN (0,1)),
    "CreatedAtUtc"         TEXT    NOT NULL DEFAULT (datetime('now')),
    CONSTRAINT "FK_Medicines_Categories_CategoryId" FOREIGN KEY ("CategoryId")
        REFERENCES "Categories" ("CategoryId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Medicines_Suppliers_SupplierId" FOREIGN KEY ("SupplierId")
        REFERENCES "Suppliers" ("SupplierId") ON DELETE RESTRICT,
    CONSTRAINT "CK_Medicines_QuantityInStock" CHECK ("QuantityInStock" >= 0),
    CONSTRAINT "CK_Medicines_ReorderLevel"    CHECK ("ReorderLevel" >= 0),
    CONSTRAINT "CK_Medicines_UnitPrice"       CHECK (CAST("UnitPrice" AS REAL) > 0)
);
CREATE UNIQUE INDEX "IX_Medicines_Sku"        ON "Medicines" ("Sku");
CREATE INDEX        "IX_Medicines_CategoryId" ON "Medicines" ("CategoryId");
CREATE INDEX        "IX_Medicines_SupplierId" ON "Medicines" ("SupplierId");

-- ---------- 4. StockTransactions (insert-only stock ledger) ----------
CREATE TABLE "StockTransactions" (
    "StockTransactionId" INTEGER NOT NULL CONSTRAINT "PK_StockTransactions" PRIMARY KEY AUTOINCREMENT,
    "MedicineId"         INTEGER NOT NULL,
    "Type"               TEXT    NOT NULL CHECK ("Type" IN ('Received','Dispensed','Returned','WrittenOff')),
    "Quantity"           INTEGER NOT NULL,
    "Notes"              TEXT    NULL,
    "TransactionDateUtc" TEXT    NOT NULL DEFAULT (datetime('now')),
    "PerformedByUserId"  TEXT    NOT NULL,
    CONSTRAINT "FK_StockTransactions_Medicines_MedicineId" FOREIGN KEY ("MedicineId")
        REFERENCES "Medicines" ("MedicineId") ON DELETE CASCADE,
    CONSTRAINT "FK_StockTransactions_AspNetUsers_PerformedByUserId" FOREIGN KEY ("PerformedByUserId")
        REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "CK_StockTransactions_Quantity" CHECK ("Quantity" > 0)
);
CREATE INDEX "IX_StockTransactions_MedicineId_TransactionDateUtc" ON "StockTransactions" ("MedicineId", "TransactionDateUtc");
CREATE INDEX "IX_StockTransactions_PerformedByUserId" ON "StockTransactions" ("PerformedByUserId");
