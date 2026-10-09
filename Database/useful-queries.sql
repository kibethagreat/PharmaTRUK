-- Handy queries for the sqlite3 shell:   sqlite3 app.db ".read Database/useful-queries.sql"

-- Low stock
SELECT "Name","QuantityInStock","ReorderLevel" FROM "Medicines" WHERE "QuantityInStock" <= "ReorderLevel";

-- Expired or expiring in the next 90 days
SELECT "Name","ExpiryDate" FROM "Medicines" WHERE date("ExpiryDate") <= date('now','+90 day') ORDER BY "ExpiryDate";

-- Stock value per category
SELECT c."Name" AS Category, COUNT(*) AS Items, SUM(m."QuantityInStock") AS Units,
       ROUND(SUM(CAST(m."UnitPrice" AS REAL) * m."QuantityInStock"), 2) AS Value
FROM "Medicines" m JOIN "Categories" c ON c."CategoryId" = m."CategoryId"
GROUP BY c."Name" ORDER BY Value DESC;

-- Audit trail for one medicine
SELECT t."TransactionDateUtc", t."Type", t."Quantity", u."UserName", t."Notes"
FROM "StockTransactions" t JOIN "AspNetUsers" u ON u."Id" = t."PerformedByUserId"
WHERE t."MedicineId" = 1 ORDER BY t."TransactionDateUtc" DESC;
