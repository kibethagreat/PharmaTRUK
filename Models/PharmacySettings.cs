namespace PharmaTrack.Models;

/// <summary>Business settings bound from the "Pharmacy" section of appsettings.json.</summary>
public class PharmacySettings
{
    public const string SectionName = "Pharmacy";

    /// <summary>Medicines expiring within this many days are flagged "expiring soon".</summary>
    public int ExpiryWarningDays { get; set; } = 90;

    /// <summary>Rows per page in list screens.</summary>
    public int PageSize { get; set; } = 10;

    /// <summary>Role automatically given to newly registered users.</summary>
    public string DefaultRole { get; set; } = AppRoles.Pharmacist;

    /// <summary>Look-back window (days) for the stock-movement report.</summary>
    public int MovementReportDays { get; set; } = 30;
}

/// <summary>Demo accounts / data created on first start. Change the passwords before deploying!</summary>
public class SeedSettings
{
    public const string SectionName = "Seed";

    public bool CreateSampleData { get; set; } = true;
    public string AdminEmail { get; set; } = "admin@pharmatrack.local";
    public string AdminPassword { get; set; } = string.Empty;
    public string PharmacistEmail { get; set; } = "pharmacist@pharmatrack.local";
    public string PharmacistPassword { get; set; } = string.Empty;
}
