using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class CreateNew : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParkingLots",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Location = table.Column<string>(type: "TEXT", nullable: false),
                    Capacity = table.Column<int>(type: "INTEGER", nullable: false),
                    Available = table.Column<int>(type: "INTEGER", nullable: false),
                    Reserved = table.Column<int>(type: "INTEGER", nullable: false),
                    Tariff = table.Column<decimal>(type: "decimal(8,2)", nullable: false),
                    DayTariff = table.Column<decimal>(type: "decimal(8,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingLots", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ParkingSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ParkingLotId = table.Column<int>(type: "INTEGER", nullable: false),
                    LicensePlate = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    User = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Started = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Stopped = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                columns: table => new
                {
                    Token = table.Column<string>(type: "TEXT", nullable: false),
                    Username = table.Column<string>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    DateTimeExp = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Token);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Username = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    Password = table.Column<string>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    ParkingLotId = table.Column<int>(type: "INTEGER", nullable: false),
                    StartTime = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    EndTime = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Cost = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reservations", x => x.ID);
                    table.ForeignKey(
                        name: "FK_Reservations_ParkingLots_ParkingLotId",
                        column: x => x.ParkingLotId,
                        principalTable: "ParkingLots",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reservations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vehicles",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    LicensePlate = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Make = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Model = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Color = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Year = table.Column<int>(type: "INTEGER", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehicles", x => x.ID);
                    table.ForeignKey(
                        name: "FK_Vehicles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Transaction = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    InitiatorId = table.Column<int>(type: "INTEGER", nullable: true),
                    ReservationId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Completed = table.Column<bool>(type: "INTEGER", nullable: false),
                    Hash = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Payments_Reservations_ReservationId",
                        column: x => x.ReservationId,
                        principalTable: "Reservations",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Payments_Users_InitiatorId",
                        column: x => x.InitiatorId,
                        principalTable: "Users",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "BillingInformations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PaymentId = table.Column<long>(type: "INTEGER", nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Date = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Method = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    Issuer = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    Bank = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillingInformations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BillingInformations_Payments_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "Payments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Refunds",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PaymentId = table.Column<long>(type: "INTEGER", nullable: false),
                    RefundCreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Refunds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Refunds_Payments_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "Payments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ParkingLots",
                columns: new[] { "ID", "Available", "Capacity", "DayTariff", "Location", "Name", "Reserved", "Tariff" },
                values: new object[,]
                {
                    { 1, 75, 100, 15.00m, "123 Main St", "Downtown Parking", 10, 2.50m },
                    { 2, 150, 200, 18.00m, "45 River Rd", "Riverside Garage", 20, 3.00m },
                    { 3, 450, 500, 12.00m, "1 Airport Way", "Airport Longterm", 30, 1.50m }
                });

            migrationBuilder.InsertData(
                table: "ParkingSessions",
                columns: new[] { "Id", "LicensePlate", "ParkingLotId", "Started", "Stopped", "User" },
                values: new object[,]
                {
                    { 1, "ABC123", 1, new DateTime(2025, 10, 17, 9, 0, 0, 0, DateTimeKind.Utc), null, "alice" },
                    { 2, "XYZ789", 2, new DateTime(2025, 10, 17, 14, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 10, 17, 18, 0, 0, 0, DateTimeKind.Utc), "bob" },
                    { 3, "JKL456", 1, new DateTime(2025, 10, 15, 7, 30, 0, 0, DateTimeKind.Utc), new DateTime(2025, 10, 15, 12, 0, 0, 0, DateTimeKind.Utc), "alice" }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "ID", "Email", "Password", "Role", "Username" },
                values: new object[,]
                {
                    { 1, "alice@example.com", "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG", "Customer", "alice" },
                    { 2, "bob@example.com", "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG", "Customer", "bob" }
                });

            migrationBuilder.InsertData(
                table: "Reservations",
                columns: new[] { "ID", "Cost", "CreatedAt", "EndTime", "ParkingLotId", "StartTime", "Status", "UserId" },
                values: new object[,]
                {
                    { 1, 10.50m, new DateTime(2025, 10, 17, 8, 0, 0, 0, DateTimeKind.Utc), new DateTimeOffset(new DateTime(2025, 10, 17, 12, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, new DateTimeOffset(new DateTime(2025, 10, 17, 8, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0, 1 },
                    { 2, 25.00m, new DateTime(2025, 10, 17, 9, 0, 0, 0, DateTimeKind.Utc), new DateTimeOffset(new DateTime(2025, 10, 17, 13, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, new DateTimeOffset(new DateTime(2025, 10, 17, 9, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0, 1 },
                    { 3, 100.99m, new DateTime(2025, 10, 17, 10, 0, 0, 0, DateTimeKind.Utc), new DateTimeOffset(new DateTime(2025, 10, 17, 14, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2, new DateTimeOffset(new DateTime(2025, 10, 17, 10, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0, 1 },
                    { 4, 5.00m, new DateTime(2025, 10, 17, 11, 0, 0, 0, DateTimeKind.Utc), new DateTimeOffset(new DateTime(2025, 10, 17, 15, 45, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, new DateTimeOffset(new DateTime(2025, 10, 17, 11, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, 1 },
                    { 5, 12.75m, new DateTime(2025, 10, 17, 8, 15, 0, 0, DateTimeKind.Utc), new DateTimeOffset(new DateTime(2025, 10, 17, 12, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2, new DateTimeOffset(new DateTime(2025, 10, 17, 8, 15, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0, 2 },
                    { 6, 42.00m, new DateTime(2025, 10, 17, 9, 30, 0, 0, DateTimeKind.Utc), new DateTimeOffset(new DateTime(2025, 10, 17, 14, 15, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 3, new DateTimeOffset(new DateTime(2025, 10, 17, 9, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, 2 },
                    { 7, 7.20m, new DateTime(2025, 10, 17, 10, 45, 0, 0, DateTimeKind.Utc), new DateTimeOffset(new DateTime(2025, 10, 17, 15, 20, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, new DateTimeOffset(new DateTime(2025, 10, 17, 10, 45, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0, 2 },
                    { 8, 250.00m, new DateTime(2025, 10, 17, 11, 50, 0, 0, DateTimeKind.Utc), new DateTimeOffset(new DateTime(2025, 10, 17, 16, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 2, new DateTimeOffset(new DateTime(2025, 10, 17, 11, 50, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1, 2 }
                });

            migrationBuilder.InsertData(
                table: "Vehicles",
                columns: new[] { "ID", "Color", "CreatedAt", "LicensePlate", "Make", "Model", "UserId", "Year" },
                values: new object[,]
                {
                    { 1, "Blue", new DateTime(2025, 10, 17, 6, 0, 0, 0, DateTimeKind.Utc), "ABC123", "Toyota", "Corolla", 1, 2018 },
                    { 2, "Black", new DateTime(2025, 10, 17, 7, 0, 0, 0, DateTimeKind.Utc), "XYZ789", "Honda", "Civic", 2, 2020 },
                    { 3, "White", new DateTime(2025, 10, 17, 8, 0, 0, 0, DateTimeKind.Utc), "JKL456", "Tesla", "Model 3", 1, 2022 }
                });

            migrationBuilder.InsertData(
                table: "Payments",
                columns: new[] { "Id", "Amount", "Completed", "CreatedAt", "Hash", "InitiatorId", "ReservationId", "Transaction" },
                values: new object[,]
                {
                    { 1L, 10.50m, false, new DateTimeOffset(new DateTime(2025, 10, 17, 8, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-alice-001", 1, 1, "tx-alice-001" },
                    { 2L, 25.00m, true, new DateTimeOffset(new DateTime(2025, 10, 17, 9, 15, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-alice-002", 1, 2, "tx-alice-002" },
                    { 3L, 100.99m, true, new DateTimeOffset(new DateTime(2025, 10, 17, 10, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-alice-003", 1, 3, "tx-alice-003" },
                    { 4L, 5.00m, false, new DateTimeOffset(new DateTime(2025, 10, 17, 11, 45, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-alice-004", 1, 4, "tx-alice-004" },
                    { 5L, 12.75m, true, new DateTimeOffset(new DateTime(2025, 10, 17, 8, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-bob-001", 2, 5, "tx-bob-001" },
                    { 6L, 42.00m, false, new DateTimeOffset(new DateTime(2025, 10, 17, 9, 45, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-bob-002", 2, 6, "tx-bob-002" },
                    { 7L, 7.20m, true, new DateTimeOffset(new DateTime(2025, 10, 17, 10, 50, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-bob-003", 2, 7, "tx-bob-003" },
                    { 8L, 250.00m, false, new DateTimeOffset(new DateTime(2025, 10, 17, 12, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-bob-004", 2, 8, "tx-bob-004" }
                });

            migrationBuilder.InsertData(
                table: "BillingInformations",
                columns: new[] { "Id", "Amount", "Bank", "Date", "Issuer", "Method", "PaymentId" },
                values: new object[,]
                {
                    { 1L, 25.00m, "Bank A", new DateTimeOffset(new DateTime(2025, 10, 17, 9, 20, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Visa", "Card", 2L },
                    { 2L, 100.99m, "Bank B", new DateTimeOffset(new DateTime(2025, 10, 17, 10, 35, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Mastercard", "Card", 3L }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BillingInformations_PaymentId",
                table: "BillingInformations",
                column: "PaymentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_InitiatorId",
                table: "Payments",
                column: "InitiatorId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ReservationId",
                table: "Payments",
                column: "ReservationId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_Transaction",
                table: "Payments",
                column: "Transaction",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_PaymentId",
                table: "Refunds",
                column: "PaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ParkingLotId",
                table: "Reservations",
                column: "ParkingLotId");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_UserId",
                table: "Reservations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_LicensePlate",
                table: "Vehicles",
                column: "LicensePlate");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_UserId",
                table: "Vehicles",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BillingInformations");

            migrationBuilder.DropTable(
                name: "ParkingSessions");

            migrationBuilder.DropTable(
                name: "Refunds");

            migrationBuilder.DropTable(
                name: "Sessions");

            migrationBuilder.DropTable(
                name: "Vehicles");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "Reservations");

            migrationBuilder.DropTable(
                name: "ParkingLots");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
