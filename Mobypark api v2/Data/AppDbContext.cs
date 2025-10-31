using System;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using ParkingAPI.Models;

namespace Mobypark_api_v2.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<User> Users { get; set; }
        public DbSet<Mobypark_api_v2.Models.Session> Sessions { get; set; }
        public DbSet<Payment> Payments { get; set; } = null!;
        public DbSet<BillingInformation> BillingInformations { get; set; } = null!;
        public DbSet<ParkingSession> ParkingSessions { get; set; } = null!;
        public DbSet<Vehicle> Vehicles { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ----------------------
            // Payment Configuration
            // ----------------------
            modelBuilder.Entity<Payment>(b =>
            {
                b.HasKey(p => p.Id);
                b.HasIndex(p => p.Transaction).IsUnique();
                b.Property(p => p.Transaction).HasMaxLength(128).IsRequired();
                b.Property(p => p.Amount).HasPrecision(18, 2).IsRequired();
                b.Property(p => p.Hash).HasMaxLength(256);

                // FK naar User
                b.HasOne(p => p.InitiatorUser)
                    .WithMany(u => u.Payments)
                    .HasForeignKey(p => p.InitiatorId)
                    .OnDelete(DeleteBehavior.SetNull);

                // One-to-one naar BillingInformation
                b.HasOne(p => p.BillingInformation)
                    .WithOne(bi => bi.Payment)
                    .HasForeignKey<BillingInformation>(bi => bi.PaymentId)
                    .OnDelete(DeleteBehavior.Cascade);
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

            // ----------------------
            // BillingInformation Config
            // ----------------------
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


            // ----------------------
            // ParkingSession Config
            // ----------------------
            modelBuilder.Entity<ParkingSession>(b =>
            {
                b.HasKey(p => p.Id);
                b.Property(p => p.LicensePlate).HasMaxLength(32).IsRequired();
                b.Property(p => p.User).HasMaxLength(64).IsRequired();
            });

            // ----------------------
            // Vehicle Configuration
            // ----------------------
            modelBuilder.Entity<Vehicle>(b =>
            {
                b.HasKey(v => v.ID);
                b.Property(v => v.LicensePlate).HasMaxLength(20).IsRequired();
                b.Property(v => v.Make).HasMaxLength(50);
                b.Property(v => v.Model).HasMaxLength(50);
                b.Property(v => v.Color).HasMaxLength(30);
                
                // Relationship with User
                b.HasOne(v => v.User)
                    .WithMany()
                    .HasForeignKey(v => v.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Index on LicensePlate for faster lookups
                b.HasIndex(v => v.LicensePlate);
            });

            // ----------------------
            // Data seeding
            // ----------------------

            // Seed Users (✅ Role toegevoegd)
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    ID = 1,
                    Username = "alice",
                    Email = "alice@example.com",
                    Password = "Password123!",
                    Role = "USER"
                },
                new User
                {
                    ID = 2,
                    Username = "bob",
                    Email = "bob@example.com",
                    Password = "Password123!",
                    Role = "USER"
                }
            );

            // Seed Payments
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
        }

    }
}