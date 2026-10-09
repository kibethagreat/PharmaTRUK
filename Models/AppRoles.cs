namespace PharmaTrack.Models;

/// <summary>
/// Names of the application roles. Centralised so that no controller or view
/// contains a "magic string" role name.
/// </summary>
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Pharmacist = "Pharmacist";

    /// <summary>Comma separated list used in [Authorize(Roles = ...)] attributes.</summary>
    public const string AdminOrPharmacist = Admin + "," + Pharmacist;

    public static readonly string[] All = { Admin, Pharmacist };
}
