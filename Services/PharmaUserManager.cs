using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PharmaTrack.Models;

namespace PharmaTrack.Services;

/// <summary>
/// Custom UserManager that gives every newly registered user the default role
/// (Pharmacist). This lets us keep the built-in Identity registration page while still
/// guaranteeing that new accounts get role-based permissions.
/// Admins are created by the seeder or promoted from the Users screen.
/// </summary>
public class PharmaUserManager : UserManager<IdentityUser>
{
    private readonly PharmacySettings _settings;

    public PharmaUserManager(
        IUserStore<IdentityUser> store,
        IOptions<IdentityOptions> optionsAccessor,
        IPasswordHasher<IdentityUser> passwordHasher,
        IEnumerable<IUserValidator<IdentityUser>> userValidators,
        IEnumerable<IPasswordValidator<IdentityUser>> passwordValidators,
        ILookupNormalizer keyNormalizer,
        IdentityErrorDescriber errors,
        IServiceProvider services,
        ILogger<UserManager<IdentityUser>> logger,
        IOptions<PharmacySettings> pharmacySettings)
        : base(store, optionsAccessor, passwordHasher, userValidators, passwordValidators,
               keyNormalizer, errors, services, logger)
    {
        _settings = pharmacySettings.Value;
    }

    public override async Task<IdentityResult> CreateAsync(IdentityUser user, string password)
    {
        var result = await base.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await AddToRoleAsync(user, _settings.DefaultRole);
        }
        return result;
    }
}
