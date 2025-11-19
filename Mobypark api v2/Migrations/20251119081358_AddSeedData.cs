using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class AddSeedData : Migration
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

            migrationBuilder.InsertData(
                table: "BillingInformations",
                columns: new[] { "Id", "Amount", "Bank", "Date", "Issuer", "Method", "PaymentId" },
                values: new object[,]
                {
                    { 1L, 25.00m, "Bank A", new DateTimeOffset(new DateTime(2025, 10, 17, 9, 20, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Visa", "Card", 2L },
                    { 2L, 100.99m, "Bank B", new DateTimeOffset(new DateTime(2025, 10, 17, 10, 35, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Mastercard", "Card", 3L }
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
                table: "Vehicles",
                columns: new[] { "ID", "Color", "CreatedAt", "LicensePlate", "Make", "Model", "UserId", "Year" },
                values: new object[,]
                {
                    { 1, "Blue", new DateTime(2025, 10, 17, 6, 0, 0, 0, DateTimeKind.Utc), "ABC123", "Toyota", "Corolla", 1, 2018 },
                    { 2, "Black", new DateTime(2025, 10, 17, 7, 0, 0, 0, DateTimeKind.Utc), "XYZ789", "Honda", "Civic", 2, 2020 },
                    { 3, "White", new DateTime(2025, 10, 17, 8, 0, 0, 0, DateTimeKind.Utc), "JKL456", "Tesla", "Model 3", 1, 2022 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParkingLots");

            migrationBuilder.DeleteData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 1L);

            migrationBuilder.DeleteData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                table: "ParkingSessions",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "ParkingSessions",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "ParkingSessions",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Vehicles",
                keyColumn: "ID",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Vehicles",
                keyColumn: "ID",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Vehicles",
                keyColumn: "ID",
                keyValue: 3);
        }
    }
}
