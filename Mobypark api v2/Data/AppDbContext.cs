using System;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<BillingInformation> BillingInformations { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Payment>(b =>
        {
            b.HasKey(p => p.Id);
            b.HasIndex(p => p.Transaction).IsUnique();
            b.Property(p => p.Transaction).HasMaxLength(128).IsRequired();
            b.Property(p => p.Amount).HasPrecision(18, 2).IsRequired();
            b.Property(p => p.Hash).HasMaxLength(256);

            // configure the FK relationship to User.ID
            b.HasOne(p => p.InitiatorUser)
             .WithMany(u => u.Payments)
             .HasForeignKey(p => p.InitiatorId)
             .OnDelete(DeleteBehavior.SetNull);

            // one-to-one to BillingInformation (BillingInformation has the FK PaymentId)
            b.HasOne(p => p.BillingInformation)
             .WithOne(bi => bi.Payment)
             .HasForeignKey<BillingInformation>(bi => bi.PaymentId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BillingInformation>(b =>
        {
            b.HasKey(bi => bi.Id);
            b.Property(bi => bi.Amount).HasPrecision(18, 2).IsRequired();
            b.Property(bi => bi.Date).IsRequired();
            b.Property(bi => bi.Method).HasMaxLength(64);
            b.Property(bi => bi.Issuer).HasMaxLength(128);
            b.Property(bi => bi.Bank).HasMaxLength(128);
            b.HasIndex(bi => bi.PaymentId).IsUnique();
        });

        // Seed users first (principal)
        modelBuilder.Entity<User>().HasData(
            new User
            {
                ID = 1,
                Username = "alice",
                Email = "alice@example.com",
                Password = "Password123!",
                Role = "User"
            },
            new User
            {
                ID = 2,
                Username = "bob",
                Email = "bob@example.com",
                Password = "Password123!",
                Role = "User"
            }
        );

        // Seed payments (references InitiatorId -> Users.ID)
        modelBuilder.Entity<Payment>().HasData(
            new Payment
            {
                Id = 1,
                Transaction = "tx-alice-001",
                Amount = 10.50m,
                InitiatorId = 1,
                CreatedAt = new DateTimeOffset(2025, 10, 17, 08, 00, 00, TimeSpan.Zero),
                Completed = false,
                Hash = "hash-alice-001"
            },
            new Payment
            {
                Id = 2,
                Transaction = "tx-alice-002",
                Amount = 25.00m,
                InitiatorId = 1,
                CreatedAt = new DateTimeOffset(2025, 10, 17, 09, 15, 00, TimeSpan.Zero),
                Completed = true,
                Hash = "hash-alice-002"
            },
            new Payment
            {
                Id = 3,
                Transaction = "tx-alice-003",
                Amount = 100.99m,
                InitiatorId = 1,
                CreatedAt = new DateTimeOffset(2025, 10, 17, 10, 30, 00, TimeSpan.Zero),
                Completed = true,
                Hash = "hash-alice-003"
            },
            new Payment
            {
                Id = 4,
                Transaction = "tx-alice-004",
                Amount = 5.00m,
                InitiatorId = 1,
                CreatedAt = new DateTimeOffset(2025, 10, 17, 11, 45, 00, TimeSpan.Zero),
                Completed = false,
                Hash = "hash-alice-004"
            },
            new Payment
            {
                Id = 5,
                Transaction = "tx-bob-001",
                Amount = 12.75m,
                InitiatorId = 2,
                CreatedAt = new DateTimeOffset(2025, 10, 17, 08, 30, 00, TimeSpan.Zero),
                Completed = true,
                Hash = "hash-bob-001"
            },
            new Payment
            {
                Id = 6,
                Transaction = "tx-bob-002",
                Amount = 42.00m,
                InitiatorId = 2,
                CreatedAt = new DateTimeOffset(2025, 10, 17, 09, 45, 00, TimeSpan.Zero),
                Completed = false,
                Hash = "hash-bob-002"
            },
            new Payment
            {
                Id = 7,
                Transaction = "tx-bob-003",
                Amount = 7.20m,
                InitiatorId = 2,
                CreatedAt = new DateTimeOffset(2025, 10, 17, 10, 50, 00, TimeSpan.Zero),
                Completed = true,
                Hash = "hash-bob-003"
            },
            new Payment
            {
                Id = 8,
                Transaction = "tx-bob-004",
                Amount = 250.00m,
                InitiatorId = 2,
                CreatedAt = new DateTimeOffset(2025, 10, 17, 12, 00, 00, TimeSpan.Zero),
                Completed = false,
                Hash = "hash-bob-004"
            }
        );

        // Seed billing informations (one-to-one with Payments)
        modelBuilder.Entity<BillingInformation>().HasData(
            new BillingInformation
            {
                Id = 1,
                PaymentId = 2, // links to Payment.Id == 2
                Amount = 25.00m,
                Date = new DateTimeOffset(2025, 10, 17, 09, 20, 00, TimeSpan.Zero),
                Method = "card",
                Issuer = "alice",
                Bank = "Rabobank"
            },
            new BillingInformation
            {
                Id = 2,
                PaymentId = 3, // links to Payment.Id == 3
                Amount = 100.99m,
                Date = new DateTimeOffset(2025, 10, 17, 10, 35, 00, TimeSpan.Zero),
                Method = "paypal",
                Issuer = "alice",
                Bank = "PayPal"
            },
            new BillingInformation
            {
                Id = 3,
                PaymentId = 5, // links to Payment.Id == 5
                Amount = 12.75m,
                Date = new DateTimeOffset(2025, 10, 17, 08, 35, 00, TimeSpan.Zero),
                Method = "card",
                Issuer = "bob",
                Bank = "ING"
            },
            new BillingInformation
            {
                Id = 4,
                PaymentId = 7, // links to Payment.Id == 7
                Amount = 7.20m,
                Date = new DateTimeOffset(2025, 10, 17, 10, 55, 00, TimeSpan.Zero),
                Method = "cash",
                Issuer = "bob",
                Bank = null
            }
        );
    }
}