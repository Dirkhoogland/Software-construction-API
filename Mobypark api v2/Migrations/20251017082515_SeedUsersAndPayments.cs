using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class SeedUsersAndPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "ID", "Email", "Password", "Username" },
                values: new object[,]
                {
                    { 1, "alice@example.com", "Password123!", "alice" },
                    { 2, "bob@example.com", "Password123!", "bob" }
                });

            migrationBuilder.InsertData(
                table: "Payments",
                columns: new[] { "Id", "Amount", "Completed", "CreatedAt", "Hash", "InitiatorId", "Transaction" },
                values: new object[,]
                {
                    { 1L, 10.50m, false, new DateTimeOffset(new DateTime(2025, 10, 17, 8, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-alice-001", 1, "tx-alice-001" },
                    { 2L, 25.00m, true, new DateTimeOffset(new DateTime(2025, 10, 17, 9, 15, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-alice-002", 1, "tx-alice-002" },
                    { 3L, 100.99m, true, new DateTimeOffset(new DateTime(2025, 10, 17, 10, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-alice-003", 1, "tx-alice-003" },
                    { 4L, 5.00m, false, new DateTimeOffset(new DateTime(2025, 10, 17, 11, 45, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-alice-004", 1, "tx-alice-004" },
                    { 5L, 12.75m, true, new DateTimeOffset(new DateTime(2025, 10, 17, 8, 30, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-bob-001", 2, "tx-bob-001" },
                    { 6L, 42.00m, false, new DateTimeOffset(new DateTime(2025, 10, 17, 9, 45, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-bob-002", 2, "tx-bob-002" },
                    { 7L, 7.20m, true, new DateTimeOffset(new DateTime(2025, 10, 17, 10, 50, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-bob-003", 2, "tx-bob-003" },
                    { 8L, 250.00m, false, new DateTimeOffset(new DateTime(2025, 10, 17, 12, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "hash-bob-004", 2, "tx-bob-004" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 1L);

            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 3L);

            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 4L);

            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 5L);

            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 6L);

            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 7L);

            migrationBuilder.DeleteData(
                table: "Payments",
                keyColumn: "Id",
                keyValue: 8L);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 2);
        }
    }
}
