using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmaTrack.Models;

namespace PharmaTrack.Data;

/// <summary>
/// EF Core database context. Inherits the Identity tables (AspNetUsers, AspNetRoles, ...)
/// and adds the four pharmacy tables.
/// </summary>
public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // required for Identity

        builder.Entity<Category>(e =>
        {
            e.HasIndex(c => c.Name).IsUnique();
        });

        builder.Entity<Supplier>(e =>
        {
            e.HasIndex(s => s.Name).IsUnique();
        });

        builder.Entity<Medicine>(e =>
        {
            e.HasIndex(m => m.Sku).IsUnique();

            // Store enums as readable text instead of numbers
            e.Property(m => m.DosageForm).HasConversion<string>().HasMaxLength(20);

            // A category / supplier that still has medicines cannot be deleted
            e.HasOne(m => m.Category).WithMany(c => c.Medicines)
                .HasForeignKey(m => m.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(m => m.Supplier).WithMany(s => s.Medicines)
                .HasForeignKey(m => m.SupplierId).OnDelete(DeleteBehavior.Restrict);

            // Data-integrity rules enforced by the database itself
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Medicines_QuantityInStock", "\"QuantityInStock\" >= 0");
                t.HasCheckConstraint("CK_Medicines_ReorderLevel", "\"ReorderLevel\" >= 0");
                t.HasCheckConstraint("CK_Medicines_UnitPrice", "CAST(\"UnitPrice\" AS REAL) > 0");
            });
        });

        builder.Entity<StockTransaction>(e =>
        {
            e.Property(t => t.Type).HasConversion<string>().HasMaxLength(20);

            // Deleting a medicine removes its ledger rows (admin-only, confirmed action)
            e.HasOne(t => t.Medicine).WithMany(m => m.StockTransactions)
                .HasForeignKey(t => t.MedicineId).OnDelete(DeleteBehavior.Cascade);

            // A user who recorded movements cannot be deleted (keeps the audit trail intact)
            e.HasOne(t => t.PerformedBy).WithMany()
                .HasForeignKey(t => t.PerformedByUserId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(t => new { t.MedicineId, t.TransactionDateUtc });

            e.ToTable(t => t.HasCheckConstraint("CK_StockTransactions_Quantity", "\"Quantity\" > 0"));
        });
    }
}
