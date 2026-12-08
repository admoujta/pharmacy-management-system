using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;
using pharmacy_management_system.Services;
using pharmacy_management_system.Security;
using pharmacy_management_system.Services.Security;


var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add<ForcePasswordChangeFilter>());

// SERVICES METIER
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUserService>();
builder.Services.AddScoped<VenteService>();
builder.Services.AddScoped<ApprovisionnementService>();
builder.Services.AddScoped<PaiementService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CookieSessionValidator>();
builder.Services.AddScoped<ForcePasswordChangeFilter>();

// HACHAGE DES MOTS DE PASSE
builder.Services.AddScoped<
    IPasswordHasher<Utilisateur>,
    PasswordHasher<Utilisateur>>();

// SQL SERVER
builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));

// AUTHENTIFICATION
builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.LogoutPath = "/Account/Logout";

        options.Cookie.Name = "Pharmacy.Auth";
        options.Cookie.HttpOnly = true;

        options.Cookie.SecurePolicy =
            CookieSecurePolicy.Always;

        options.Cookie.SameSite = SameSiteMode.Lax;

        options.ExpireTimeSpan = TimeSpan.FromHours(8);

        options.SlidingExpiration = true;
        options.EventsType = typeof(CookieSessionValidator);
    });

// AUTORISATION RBAC
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy =
        new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole(RoleNames.Administrateur));

    options.AddPolicy("StockManagement", policy =>
        policy.RequireRole(
            RoleNames.Administrateur,
            RoleNames.Pharmacien));

    options.AddPolicy("SalesManagement", policy =>
        policy.RequireRole(
            RoleNames.Administrateur,
            RoleNames.Pharmacien,
            RoleNames.Caissier));
});

// LIMITATION DES TENTATIVES DE CONNEXION
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

// INITIALISATION ADMINISTRATEUR
if (args.Contains("--init-admin"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Initialisation reservee au developpement.");
    }

    await AdminInitializer.InitialiserAsync(app.Services);

    return;
}

// PIPELINE HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

// RESSOURCES STATIQUES
app.MapStaticAssets().AllowAnonymous();

// ROUTAGE MVC
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
