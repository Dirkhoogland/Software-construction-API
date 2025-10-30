using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class AddBillingInformationSeedfix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 1L,
                column: "Issuer",
                value: "alice");

            migrationBuilder.UpdateData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 2L,
                column: "Issuer",
                value: "alice");

            migrationBuilder.UpdateData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 3L,
                column: "Issuer",
                value: "bob");

            migrationBuilder.UpdateData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 4L,
                column: "Issuer",
                value: "bob");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 1L,
                column: "Issuer",
                value: "VISA");

            migrationBuilder.UpdateData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 2L,
                column: "Issuer",
                value: "PayPal");

            migrationBuilder.UpdateData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 3L,
                column: "Issuer",
                value: "MasterCard");

            migrationBuilder.UpdateData(
                table: "BillingInformations",
                keyColumn: "Id",
                keyValue: 4L,
                column: "Issuer",
                value: null);
        }
    }
}
