using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaTrack.Data;
using PharmaTrack.Models;
using PharmaTrack.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Configuration (no hard-coded values) ----------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.Configure<PharmacySettings>(builder.Configuration.GetSection(PharmacySettings.SectionName));
var seedSettings = builder.Configuration.GetSection(SeedSettings.SectionName).Get<SeedSettings>() ?? new SeedSettings();

// ---------- Database (SQLite through EF Core) ----------
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ---------- Authentication & authorization (ASP.NET Core Identity with roles) ----------
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;   // as in the course notes
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddUserManager<PharmaUserManager>();                 // assigns the default role at registration

builder.Services.AddScoped<InventoryReportService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ---------- HTTP pipeline ----------
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

// ---------- Create database, roles, demo users and sample data ----------
using (var scope = app.Services.CreateScope())
{
    try
    {
        await DbInitializer.InitializeAsync(scope.ServiceProvider, seedSettings);
    }
    catch (Exception ex)
    {
        scope.ServiceProvider.GetRequiredService<ILogger<Program>>()
            .LogError(ex, "An error occurred while initialising the database.");
        throw;
    }
}

app.Run();
