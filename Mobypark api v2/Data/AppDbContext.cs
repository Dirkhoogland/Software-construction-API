using System;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;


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
        public DbSet<Reservation> Reservations { get; set; } = null!;

        // Discount/coupon system
        public DbSet<DiscountCode> DiscountCodes { get; set; } = null!;
        public DbSet<DiscountUsage> DiscountUsages { get; set; } = null!;
        public DbSet<DiscountCodeParkingLot> DiscountCodeParkingLots { get; set; } = null!;
        public DbSet<DiscountCodeAllowedUser> DiscountCodeAllowedUsers { get; set; } = null!;
        public DbSet<ParkingLot> ParkingLots { get; set; }
        public DbSet<Refund> Refunds { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ----------------------
            // User configuration (map enum Role to int)
            // ----------------------
            modelBuilder.Entity<User>(b =>
            {
                // Store enum as string for compatibility with existing data and readability
                b.Property(u => u.Role).HasConversion<string>().IsRequired();
            });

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

                // Optional link to Reservation (payment-by-reservation)
                b.HasOne(p => p.Reservation)
                    .WithMany()
                    .HasForeignKey(p => p.ReservationId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Optional link to ParkingSession (payment-by-session)
                b.HasOne(p => p.ParkingSession)
                    .WithMany()
                    .HasForeignKey(p => p.ParkingSessionId)
                    .OnDelete(DeleteBehavior.SetNull);

                // One-to-one naar BillingInformation
                b.HasOne(p => p.BillingInformation)
                    .WithOne(bi => bi.Payment)
                    .HasForeignKey<BillingInformation>(bi => bi.PaymentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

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
            // Reservation Configuration

            modelBuilder.Entity<Reservation>(b =>
            {
                b.HasKey(r => r.ID);
                b.Property(r => r.UserId).IsRequired();
                b.Property(r => r.ParkingLotId).IsRequired();
                b.Property(r => r.StartTime).IsRequired();
                b.Property(r => r.EndTime).IsRequired();

                // Relationships
                b.HasOne(r => r.User)
                    .WithMany(u => u.Reservations)
                    .HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                b.HasOne(r => r.ParkingLot)
                    .WithMany(u => u.Reservations)
                    .HasForeignKey(r => r.ParkingLotId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Optional discount code relationship
                b.HasOne(r => r.DiscountCode)
                    .WithMany()
                    .HasForeignKey(r => r.DiscountCodeId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // ----------------------
            // DiscountCode Configuration
            // ----------------------
            modelBuilder.Entity<DiscountCode>(b =>
            {
                b.HasKey(d => d.Id);
                b.HasIndex(d => d.Code).IsUnique();
                b.Property(d => d.Code).HasMaxLength(64).IsRequired();
                b.Property(d => d.Value).HasPrecision(18, 2);
                b.Property(d => d.TotalDiscountedAmount).HasPrecision(18, 2);

                // Store TimeSpan? as ticks for SQLite
                b.Property(d => d.DailyWindowStart).HasConversion(
                    v => v.HasValue ? v.Value.Ticks : (long?)null,
                    v => v.HasValue ? TimeSpan.FromTicks(v.Value) : (TimeSpan?)null);

                b.Property(d => d.DailyWindowEnd).HasConversion(
                    v => v.HasValue ? v.Value.Ticks : (long?)null,
                    v => v.HasValue ? TimeSpan.FromTicks(v.Value) : (TimeSpan?)null);

            });

            modelBuilder.Entity<DiscountUsage>(b =>
            {
                b.HasKey(u => u.Id);
                b.HasIndex(u => new { u.DiscountCodeId, u.ReservationId }).IsUnique();
                b.HasIndex(u => new { u.DiscountCodeId, u.ParkingSessionId }).IsUnique();
                b.Property(u => u.OriginalAmount).HasPrecision(18, 2);
                b.Property(u => u.DiscountAmount).HasPrecision(18, 2);
                b.Property(u => u.FinalAmount).HasPrecision(18, 2);

                b.HasOne(u => u.DiscountCode)
                    .WithMany(d => d.Usages)
                    .HasForeignKey(u => u.DiscountCodeId)
                    .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(u => u.User)
                    .WithMany()
                    .HasForeignKey(u => u.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                b.HasOne(u => u.Reservation)
                    .WithMany()
                    .HasForeignKey(u => u.ReservationId)

                    .OnDelete(DeleteBehavior.SetNull);

                b.HasOne(u => u.ParkingSession)
                    .WithMany()
                    .HasForeignKey(u => u.ParkingSessionId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<ParkingSession>(b =>
            {
                b.HasOne(s => s.DiscountCode)
                    .WithMany()
                    .HasForeignKey(s => s.DiscountCodeId)
                    .OnDelete(DeleteBehavior.SetNull);

                b.Property(s => s.OriginalAmount).HasPrecision(18, 2);
                b.Property(s => s.DiscountAmount).HasPrecision(18, 2);
                b.Property(s => s.FinalAmount).HasPrecision(18, 2);
            });

            modelBuilder.Entity<DiscountCodeParkingLot>(b =>
            {
                b.HasKey(x => new { x.DiscountCodeId, x.ParkingLotId });
            });

            modelBuilder.Entity<DiscountCodeAllowedUser>(b =>
            {
                b.HasKey(x => new { x.DiscountCodeId, x.UserId });
            });

            // ----------------------
            // Data seeding
            // ----------------------

            // var hasher = new BcryptPasswordHasher();

            // Seed Users (dev/demo)
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    ID = 1,
                    Username = "Admin",
                    Email = "admin@example.com",
                    Password = "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG",
                    Role = Role.Admin
                },
                new User
                {
                    ID = 2,
                    Username = "alice",
                    Email = "alice@example.com",
                    Password = "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG", // Password is "password"
                    Role = Role.Customer
                },
                new User
                {
                    ID = 3,
                    Username = "bob",
                    Email = "bob@example.com",
                    Password = "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG", // Password is "password"
                    Role = Role.Customer
                },
                new User
                {
                    ID = 4,
                    Username = "SuperMario",
                    Email = "Mario@example.com",
                    Password = "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG",
                    Role = Role.Customer
                }
            );

            // ----------------------
            // Reservations seed
            // ----------------------
            modelBuilder.Entity<Reservation>().HasData(
                new Reservation
                {
                    ID = 1,
                    UserId = 1,
                    ParkingLotId = 1,
                    StartTime = new DateTimeOffset(2025, 10, 17, 08, 00, 00, TimeSpan.Zero),
                    EndTime = new DateTimeOffset(2025, 10, 17, 12, 00, 00, TimeSpan.Zero),
                    Status = Status.Confirmed,
                    CreatedAt = new DateTime(2025, 10, 17, 08, 00, 00, DateTimeKind.Utc),
                    Cost = 10.50m
                },
                new Reservation
                {
                    ID = 2,
                    UserId = 1,
                    ParkingLotId = 1,
                    StartTime = new DateTimeOffset(2025, 10, 17, 09, 00, 00, TimeSpan.Zero),
                    EndTime = new DateTimeOffset(2025, 10, 17, 13, 00, 00, TimeSpan.Zero),
                    Status = Status.Confirmed,
                    CreatedAt = new DateTime(2025, 10, 17, 09, 00, 00, DateTimeKind.Utc),
                    Cost = 25.00m
                },
                new Reservation
                {
                    ID = 3,
                    UserId = 1,
                    ParkingLotId = 2,
                    StartTime = new DateTimeOffset(2025, 10, 17, 10, 00, 00, TimeSpan.Zero),
                    EndTime = new DateTimeOffset(2025, 10, 17, 14, 30, 00, TimeSpan.Zero),
                    Status = Status.Confirmed,
                    CreatedAt = new DateTime(2025, 10, 17, 10, 00, 00, DateTimeKind.Utc),
                    Cost = 100.99m
                },
                new Reservation
                {
                    ID = 4,
                    UserId = 1,
                    ParkingLotId = 1,
                    StartTime = new DateTimeOffset(2025, 10, 17, 11, 00, 00, TimeSpan.Zero),
                    EndTime = new DateTimeOffset(2025, 10, 17, 15, 45, 00, TimeSpan.Zero),
                    Status = Status.Pending,
                    CreatedAt = new DateTime(2025, 10, 17, 11, 00, 00, DateTimeKind.Utc),
                    Cost = 5.00m
                },
                new Reservation
                {
                    ID = 5,
                    UserId = 2,
                    ParkingLotId = 2,
                    StartTime = new DateTimeOffset(2025, 10, 17, 08, 15, 00, TimeSpan.Zero),
                    EndTime = new DateTimeOffset(2025, 10, 17, 12, 30, 00, TimeSpan.Zero),
                    Status = Status.Confirmed,
                    CreatedAt = new DateTime(2025, 10, 17, 08, 15, 00, DateTimeKind.Utc),
                    Cost = 12.75m
                },
                new Reservation
                {
                    ID = 6,
                    UserId = 2,
                    ParkingLotId = 3,
                    StartTime = new DateTimeOffset(2025, 10, 17, 09, 30, 00, TimeSpan.Zero),
                    EndTime = new DateTimeOffset(2025, 10, 17, 14, 15, 00, TimeSpan.Zero),
                    Status = Status.Pending,
                    CreatedAt = new DateTime(2025, 10, 17, 09, 30, 00, DateTimeKind.Utc),
                    Cost = 42.00m
                },
                new Reservation
                {
                    ID = 7,
                    UserId = 2,
                    ParkingLotId = 1,
                    StartTime = new DateTimeOffset(2025, 10, 17, 10, 45, 00, TimeSpan.Zero),
                    EndTime = new DateTimeOffset(2025, 10, 17, 15, 20, 00, TimeSpan.Zero),
                    Status = Status.Confirmed,
                    CreatedAt = new DateTime(2025, 10, 17, 10, 45, 00, DateTimeKind.Utc),
                    Cost = 7.20m
                },
                new Reservation
                {
                    ID = 8,
                    UserId = 2,
                    ParkingLotId = 2,
                    StartTime = new DateTimeOffset(2025, 10, 17, 11, 50, 00, TimeSpan.Zero),
                    EndTime = new DateTimeOffset(2025, 10, 17, 16, 30, 00, TimeSpan.Zero),
                    Status = Status.Pending,
                    CreatedAt = new DateTime(2025, 10, 17, 11, 50, 00, DateTimeKind.Utc),
                    Cost = 250.00m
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
                    ReservationId = 1,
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
                    ReservationId = 2,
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
                    ReservationId = 3,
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
                    ReservationId = 4,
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
                    ReservationId = 5,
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
                    ReservationId = 6,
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
                    ReservationId = 7,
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
                    ReservationId = 8,
                    CreatedAt = new DateTimeOffset(2025, 10, 17, 12, 00, 00, TimeSpan.Zero),
                    Completed = false,
                    Hash = "hash-bob-004"
                }
            );

            // ----------------------
            // BillingInformation seed (linked to Payment.Id 2 and 3)
            // ----------------------
            modelBuilder.Entity<BillingInformation>().HasData(
                new BillingInformation
                {
                    Id = 1,
                    PaymentId = 2,
                    Amount = 25.00m,
                    Date = new DateTimeOffset(2025, 10, 17, 09, 20, 00, TimeSpan.Zero),
                    Method = "Card",
                    Issuer = "Visa",
                    Bank = "Bank A"
                },
                new BillingInformation
                {
                    Id = 2,
                    PaymentId = 3,
                    Amount = 100.99m,
                    Date = new DateTimeOffset(2025, 10, 17, 10, 35, 00, TimeSpan.Zero),
                    Method = "Card",
                    Issuer = "Mastercard",
                    Bank = "Bank B"
                }
            );

            // ----------------------
            // ParkingLots seed
            // ----------------------
            modelBuilder.Entity<ParkingLot>().HasData(
                new ParkingLot
                {
                    ID = 1,
                    Name = "Downtown Parking",
                    Location = "123 Main St",
                    Capacity = 100,
                    Available = 75,
                    Reserved = 10,
                    Tariff = 2.50m,
                    DayTariff = 15.00m
                },
                new ParkingLot
                {
                    ID = 2,
                    Name = "Riverside Garage",
                    Location = "45 River Rd",
                    Capacity = 200,
                    Available = 150,
                    Reserved = 20,
                    Tariff = 3.00m,
                    DayTariff = 18.00m
                },
                new ParkingLot
                {
                    ID = 3,
                    Name = "Airport Longterm",
                    Location = "1 Airport Way",
                    Capacity = 500,
                    Available = 450,
                    Reserved = 30,
                    Tariff = 1.50m,
                    DayTariff = 12.00m
                }
            );

            // ----------------------
            // Vehicles seed
            // ----------------------
            modelBuilder.Entity<Vehicle>().HasData(
                new Vehicle
                {
                    ID = 1,
                    UserId = 1,
                    LicensePlate = "ABC123",
                    Make = "Toyota",
                    Model = "Corolla",
                    Color = "Blue",
                    Year = 2018,
                    CreatedAt = new DateTime(2025, 10, 17, 06, 00, 00, DateTimeKind.Utc)
                },
                new Vehicle
                {
                    ID = 2,
                    UserId = 2,
                    LicensePlate = "XYZ789",
                    Make = "Honda",
                    Model = "Civic",
                    Color = "Black",
                    Year = 2020,
                    CreatedAt = new DateTime(2025, 10, 17, 07, 00, 00, DateTimeKind.Utc)
                },
                new Vehicle
                {
                    ID = 3,
                    UserId = 1,
                    LicensePlate = "JKL456",
                    Make = "Tesla",
                    Model = "Model 3",
                    Color = "White",
                    Year = 2022,
                    CreatedAt = new DateTime(2025, 10, 17, 08, 00, 00, DateTimeKind.Utc)
                }
            );

            // ----------------------
            // ParkingSessions seed
            // ----------------------
            modelBuilder.Entity<ParkingSession>().HasData(
                new ParkingSession
                {
                    Id = 1,
                    ParkingLotId = 1,
                    LicensePlate = "ABC123",
                    User = "alice",
                    Started = new DateTime(2025, 10, 17, 09, 00, 00, DateTimeKind.Utc),
                    Stopped = null
                },
                new ParkingSession
                {
                    Id = 2,
                    ParkingLotId = 2,
                    LicensePlate = "XYZ789",
                    User = "bob",
                    Started = new DateTime(2025, 10, 17, 14, 00, 00, DateTimeKind.Utc),
                    Stopped = new DateTime(2025, 10, 17, 18, 00, 00, DateTimeKind.Utc)
                },
                new ParkingSession
                {
                    Id = 3,
                    ParkingLotId = 1,
                    LicensePlate = "JKL456",
                    User = "alice",
                    Started = new DateTime(2025, 10, 15, 07, 30, 00, DateTimeKind.Utc),
                    Stopped = new DateTime(2025, 10, 15, 12, 00, 00, DateTimeKind.Utc)
                }
            );
        }
    }
}