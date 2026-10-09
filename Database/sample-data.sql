-- Optional sample rows for the hand-built database (the app seeds its own data on first start).
PRAGMA foreign_keys = ON;
INSERT INTO "AspNetUsers" ("Id","UserName","Email") VALUES ('demo-user-1','demo@pharmatrack.local','demo@pharmatrack.local');

INSERT INTO "Categories" ("Name","Description") VALUES
 ('Antibiotics','Medicines that treat bacterial infections'),
 ('Analgesics','Pain relief and fever reducers'),
 ('Antihypertensives','Blood pressure control');

INSERT INTO "Suppliers" ("Name","ContactPerson","Phone","Email","Address") VALUES
 ('MediSource Wholesale','Grace Mensah','+233 20 000 1111','orders@medisource.example','12 Industrial Rd, Accra'),
 ('HealthLink Distributors','Daniel Owusu','+233 24 000 2222','sales@healthlink.example','45 Market St, Kumasi');

INSERT INTO "Medicines" ("Name","GenericName","Sku","DosageForm","Strength","CategoryId","SupplierId","UnitPrice","QuantityInStock","ReorderLevel","ExpiryDate","RequiresPrescription") VALUES
 ('Amoxil 500','Amoxicillin','ANT-AMX-500','Capsule','500 mg',1,1,4.50,220,50,'2027-11-30',1),
 ('Panadol Extra','Paracetamol','ANA-PAR-500','Tablet','500 mg',2,2,1.20,640,100,'2028-02-28',0);

INSERT INTO "StockTransactions" ("MedicineId","Type","Quantity","Notes","PerformedByUserId") VALUES
 (1,'Received',220,'Opening stock','demo-user-1'),
 (2,'Received',640,'Opening stock','demo-user-1');
