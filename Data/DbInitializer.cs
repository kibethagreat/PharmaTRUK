using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaTrack.Models;

namespace PharmaTrack.Data;

/// <summary>Creates the database, roles, demo users and (optionally) sample inventory on first run.</summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, SeedSettings seed)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        // Apply migrations if they exist (dotnet ef migrations add ...), otherwise create the schema directly.
        if (context.Database.GetMigrations().Any())
            await context.Database.MigrateAsync();
        else
            await context.Database.EnsureCreatedAsync();

        // 1. Roles
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2. Demo users (skipped when no password is configured)
        var admin = await EnsureUserAsync(userManager, logger, seed.AdminEmail, seed.AdminPassword, AppRoles.Admin);
        await EnsureUserAsync(userManager, logger, seed.PharmacistEmail, seed.PharmacistPassword, AppRoles.Pharmacist);

        // 3. Sample data
        if (seed.CreateSampleData && admin != null && !await context.Medicines.AnyAsync())
            await SeedInventoryAsync(context, admin.Id);
    }

    private static async Task<IdentityUser?> EnsureUserAsync(
        UserManager<IdentityUser> userManager, ILogger logger, string email, string password, string role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return null;

        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(user, password); // PharmaUserManager adds default role
            if (!result.Succeeded)
            {
                logger.LogError("Could not create seed user {Email}: {Errors}", email,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return null;
            }
        }

        // Make sure the user has exactly the intended role
        var current = await userManager.GetRolesAsync(user);
        if (!current.Contains(role) || current.Count != 1)
        {
            await userManager.RemoveFromRolesAsync(user, current);
            await userManager.AddToRoleAsync(user, role);
        }
        return user;
    }

    private static async Task SeedInventoryAsync(ApplicationDbContext context, string userId)
    {
        var categories = new[]
        {
            new Category { Name = "Antibiotics", Description = "Medicines that treat bacterial infections" },
            new Category { Name = "Analgesics", Description = "Pain relief and fever reducers" },
            new Category { Name = "Antihypertensives", Description = "Blood pressure control" },
            new Category { Name = "Antidiabetics", Description = "Diabetes management" },
            new Category { Name = "Antihistamines", Description = "Allergy relief" },
            new Category { Name = "Vitamins & Supplements", Description = "Nutritional support" }
        };
        var suppliers = new[]
        {
            new Supplier { Name = "MediSource Wholesale", ContactPerson = "Grace Mensah", Phone = "+233 20 000 1111", Email = "orders@medisource.example", Address = "12 Industrial Rd, Accra" },
            new Supplier { Name = "HealthLink Distributors", ContactPerson = "Daniel Owusu", Phone = "+233 24 000 2222", Email = "sales@healthlink.example", Address = "45 Market St, Kumasi" },
            new Supplier { Name = "PureCare Pharma", ContactPerson = "Ama Boateng", Phone = "+233 27 000 3333", Email = "supply@purecare.example", Address = "7 Harbour Ave, Tema" }
        };
        context.Categories.AddRange(categories);
        context.Suppliers.AddRange(suppliers);
        await context.SaveChangesAsync();

        var today = DateTime.Today;
        Medicine M(string name, string generic, string sku, DosageForm form, string strength, Category c, Supplier s,
                   decimal price, int qty, int reorder, int expiresInDays, bool rx) => new()
        {
            Name = name, GenericName = generic, Sku = sku, DosageForm = form, Strength = strength,
            CategoryId = c.CategoryId, SupplierId = s.SupplierId, UnitPrice = price,
            QuantityInStock = qty, ReorderLevel = reorder,
            ExpiryDate = today.AddDays(expiresInDays), RequiresPrescription = rx
        };

        var medicines = new[]
        {
            M("Amoxil 500", "Amoxicillin", "ANT-AMX-500", DosageForm.Capsule, "500 mg", categories[0], suppliers[0], 4.50m, 220, 50, 400, true),
            M("Zithro 250", "Azithromycin", "ANT-AZI-250", DosageForm.Tablet, "250 mg", categories[0], suppliers[0], 9.80m, 18, 30, 60, true),
            M("Panadol Extra", "Paracetamol", "ANA-PAR-500", DosageForm.Tablet, "500 mg", categories[1], suppliers[1], 1.20m, 640, 100, 500, false),
            M("Brufen 400", "Ibuprofen", "ANA-IBU-400", DosageForm.Tablet, "400 mg", categories[1], suppliers[1], 2.10m, 0, 60, 300, false),
            M("Norvasc 5", "Amlodipine", "HTN-AML-005", DosageForm.Tablet, "5 mg", categories[2], suppliers[2], 6.75m, 130, 40, 25, true),
            M("Cozaar 50", "Losartan", "HTN-LOS-050", DosageForm.Tablet, "50 mg", categories[2], suppliers[2], 7.40m, 95, 40, 540, true),
            M("Glucophage 850", "Metformin", "DIA-MET-850", DosageForm.Tablet, "850 mg", categories[3], suppliers[0], 3.60m, 310, 80, 365, true),
            M("Lantus SoloStar", "Insulin glargine", "DIA-INS-100", DosageForm.Injection, "100 IU/ml", categories[3], suppliers[2], 38.00m, 12, 15, 150, true),
            M("Cetirizine 10", "Cetirizine", "AHS-CET-010", DosageForm.Tablet, "10 mg", categories[4], suppliers[1], 1.80m, 260, 50, -20, false),
            M("Piriton Syrup", "Chlorphenamine", "AHS-CHL-SYR", DosageForm.Syrup, "2 mg/5 ml", categories[4], suppliers[1], 5.25m, 40, 20, 200, false),
            M("Vitamin C 1000", "Ascorbic acid", "VIT-VTC-1000", DosageForm.Tablet, "1000 mg", categories[5], suppliers[0], 8.90m, 175, 40, 700, false),
            M("Folic Acid 5", "Folic acid", "VIT-FOL-005", DosageForm.Tablet, "5 mg", categories[5], suppliers[2], 2.95m, 22, 30, 45, false)
        };
        context.Medicines.AddRange(medicines);
        await context.SaveChangesAsync();

        // Opening-balance ledger entries so the stock history is consistent with the quantities
        foreach (var m in medicines.Where(m => m.QuantityInStock > 0))
        {
            context.StockTransactions.Add(new StockTransaction
            {
                MedicineId = m.MedicineId, Type = TransactionType.Received, Quantity = m.QuantityInStock,
                Notes = "Opening stock (seed data)", PerformedByUserId = userId,
                TransactionDateUtc = DateTime.UtcNow.AddDays(-14)
            });
        }
        await context.SaveChangesAsync();
    }
}
