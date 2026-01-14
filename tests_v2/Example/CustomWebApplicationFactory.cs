using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mobypark_api_v2;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Services.Security;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private SqliteConnection _connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open(); // Keep connection alive for the lifetime of the factory

        builder.ConfigureServices(services =>
        {
            // Remove existing AppDbContext registration
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            // Register AppDbContext with SQLite in-memory
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });

            // Build provider & create database
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated(); // Create tables (runs migrations/OnModelCreating seed)
            
            // Manual seeding of default test users (if not already present from migrations)
            SeedTestData(db);
        });
    }

    private void SeedTestData(AppDbContext db)
    {
        // Check if users already exist
        if (db.Users.Any(u => u.Username == "alice"))
            return; // Already seeded

        var hasher = new BcryptPasswordHasher();
        var alice = new User
        {
            Username = "alice",
            Email = "alice@example.com",
            Password = hasher.Hash("password"),
            Role = Role.Customer
        };

        var bob = new User
        {
            Username = "bob",
            Email = "bob@example.com",
            Password = hasher.Hash("password"),
            Role = Role.Customer
        };

        db.Users.Add(alice);
        db.Users.Add(bob);
        db.SaveChanges();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection?.Close();
            _connection?.Dispose();
        }
    }
}
