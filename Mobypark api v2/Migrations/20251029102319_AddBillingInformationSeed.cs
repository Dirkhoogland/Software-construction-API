using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class AddBillingInformationSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "Users",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.InsertData(
                table: "BillingInformations",
                columns: new[] { "Id", "Amount", "Bank", "Date", "Issuer", "Method", "PaymentId" },
                values: new object[,]
                {
                    { 1L, 25.00m, "Rabobank", new DateTimeOffset(new DateTime(2025, 10, 17, 9, 20, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "VISA", "card", 2L },
                    { 2L, 100.99m, "PayPal", new DateTimeOffset(new DateTime(2025, 10, 17, 10, 35, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "PayPal", "paypal", 3L },
                    { 3L, 12.75m, "ING", new DateTimeOffset(new DateTime(2025, 10, 17, 8, 35, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "MasterCard", "card", 5L },
                    { 4L, 7.20m, null, new DateTimeOffset(new DateTime(2025, 10, 17, 10, 55, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "cash", 7L }
                });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 1,
                column: "Role",
                value: "User");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 2,
                column: "Role",
                value: "User");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 1L);

            migrationBuilder.DeleteData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 2L);

            migrationBuilder.DeleteData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 3L);

            migrationBuilder.DeleteData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 4L);

            migrationBuilder.DropColumn(
                name: "Role",
                table: "Users");
        }
    }
}
