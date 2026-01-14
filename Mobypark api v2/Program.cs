using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Data;
using Mobypark_api_v2;
using Mobypark_api_v2.Services;
using Mobypark_api_v2.Models;
using Microsoft.OpenApi.Models;
using Mobypark_api_v2.Models.Enums;
using System.IO;
using System.Text;
using Mobypark_api_v2.Services.Security;
using System.Text.Json.Serialization;
using System.Diagnostics.CodeAnalysis;

var builder = WebApplication.CreateBuilder(args);

// Simple .env loader (development convenience). ASP.NET Core doesn't auto-load .env files.
// This parses KEY=VALUE lines, ignoring comments (#) and blank lines, trims quotes and whitespace.
try
{
    var envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
    if (File.Exists(envPath))
    {
        foreach (var rawLine in File.ReadAllLines(envPath, Encoding.UTF8))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                continue;
            var sepIndex = line.IndexOf('=');
            if (sepIndex < 1)
                continue; // Skip malformed
            var key = line.Substring(0, sepIndex).Trim();
            var value = line.Substring(sepIndex + 1).Trim();
            // Remove optional surrounding quotes
            if (value.Length >= 2 && ((value.StartsWith("\"") && value.EndsWith("\"")) || (value.StartsWith("'") && value.EndsWith("'"))))
            {
                value = value.Substring(1, value.Length - 2);
            }
            if (!string.IsNullOrWhiteSpace(key))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
catch
{
    // Silent failure; environment loading is non-critical.
}

// Add services to the container.
// Services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")!));
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });
// Auth-related services (in-memory stores & hashing)
builder.Services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddScoped<IUserStore, UserStore>();
builder.Services.AddScoped<ISessionStore, SessionStore>();
builder.Services.AddScoped<IPriceCalculator, PriceCalculator>();
builder.Services.AddScoped<IDiscountService, DiscountService>();
// Add header-based authentication using Session-Token
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = "SessionToken";
    options.DefaultChallengeScheme = "SessionToken";
    options.DefaultForbidScheme = "SessionToken";
})
.AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, SessionTokenAuthenticationHandler>(
    "SessionToken", options => { }
);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{

    c.AddSecurityDefinition("SessionToken", new OpenApiSecurityScheme
    {
        Name = "Session-Token", // Custom header name for session token
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Session token returned from /login"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "SessionToken"
                }
            },
            Array.Empty<string>()
        }
    });
});



builder.Services.AddScoped<ParkingSessionService>();

var app = builder.Build();

// Apply EF Core migrations at startup (no EnsureCreated) so schema comes from migrations
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var env = app.Environment;

    // if(env.IsEnvironment("Testing"))
    // {
    //     db.Database.EnsureCreated();
    // }
    // else
    // {
    //     db.Database.Migrate();
    // }
    // if (!app.Environment.IsProduction())
    // {
    //    db.Database.Migrate();
    // }
    //db.Database.Migrate();

    // SuperAdmin bootstrap (idempotent and production-safe)
    //
    // How to provide environment variables:
    // - Local .env (development):
    //   ASP.NET Core does not automatically read .env files. Either export variables before running
    //   or use a dotenv loader/package locally. For a one-off run in PowerShell:
    //     $env:SUPERADMIN_EMAIL="admin@example.com"; $env:SUPERADMIN_PASSWORD="<strong-password>"; dotnet run
    //   Or load from .env in the current process (example PowerShell snippet):
    //     Get-Content .env | ForEach-Object { $n,$v = $_ -split '=',2; if($n -and $v){ $env:$n = $v } } ; dotnet run
    //
    // - GitHub Actions (CI/CD):
    //   Add repository Secrets SUPERADMIN_EMAIL and SUPERADMIN_PASSWORD, then map in workflow:
    //     env:
    //       SUPERADMIN_EMAIL: ${{ secrets.SUPERADMIN_EMAIL }}
    //       SUPERADMIN_PASSWORD: ${{ secrets.SUPERADMIN_PASSWORD }}
    //
    // - Production servers:
    //   Set OS-level environment variables for the app service/process (e.g., systemd Environment=,
    //   IIS/App Service app settings, Docker Compose env: [SUPERADMIN_EMAIL, SUPERADMIN_PASSWORD]).
    //
    // Notes:
    // - Never log or print secret values. This block only logs placeholders.
    // - Bootstrap runs once and is idempotent: it will create the SuperAdmin if missing,
    //   ensure the role is set, and will not reset passwords.
    try
    {
        var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("Bootstrap");

        // Ensure database is reachable; skip if not (avoid breaking startup/tests)
        try
        {
            if (!db.Database.CanConnect())
            {
                logger.LogWarning("[Bootstrap] Database not reachable; skipping SuperAdmin creation.");
            }
            else
            {
                var email = Environment.GetEnvironmentVariable("SUPERADMIN_EMAIL");
                var password = Environment.GetEnvironmentVariable("SUPERADMIN_PASSWORD");

                var superAdminExists = db.Users.AsNoTracking().Any(u => u.Role == Role.SuperAdmin);
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    if (!superAdminExists)
                    {
                        // Previously threw an exception here; changed to a warning to avoid confusing startup errors.
                        logger.LogWarning("[Bootstrap] SUPERADMIN_* env vars missing and no SuperAdmin exists. App starting without one. Set SUPERADMIN_EMAIL and SUPERADMIN_PASSWORD to create it.");
                    }
                    else
                    {
                        logger.LogInformation("[Bootstrap] SuperAdmin already exists; env vars not provided — skipping creation.");
                    }
                }
                else
                {
                    // Look up by email; do not assume Username uniqueness
                    var existing = db.Users.AsNoTracking().FirstOrDefault(u => u.Email == email);

                    if (existing == null)
                    {
                        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
                        var superAdmin = new User
                        {
                            Username = email,
                            Email = email,
                            Password = hasher.Hash(password), // BCrypt via registered IPasswordHasher
                            Role = Role.SuperAdmin
                        };

                        db.Users.Add(superAdmin);
                        db.SaveChanges();
                        logger.LogInformation("[Bootstrap] SuperAdmin user created for {Email}.", email);
                    }
                    else
                    {
                        // Ensure the role is SuperAdmin; do not modify password here
                        if (existing.Role != Role.SuperAdmin)
                        {
                            var tracked = db.Users.First(u => u.ID == existing.ID);
                            tracked.Role = Role.SuperAdmin;
                            db.SaveChanges();
                            logger.LogInformation("[Bootstrap] Updated role to SuperAdmin for {Email}.", email);
                        }
                        else
                        {
                            logger.LogInformation("[Bootstrap] SuperAdmin already ensured for {Email}.", email);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Do not fail app startup due to bootstrap; log and continue
            logger.LogWarning(ex, "[Bootstrap] Skipping SuperAdmin creation due to database state.");
        }
    }
    catch
    {
        // Swallow any DI/logging resolution issues; not critical to app startup
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

[ExcludeFromCodeCoverage]
// Required for integration tests using WebApplicationFactory<Program>
public partial class Program { }