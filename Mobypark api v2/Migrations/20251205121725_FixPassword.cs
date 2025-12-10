using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class FixPassword : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 1,
                column: "Password",
                value: "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 2,
                column: "Password",
                value: "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 3,
                column: "Password",
                value: "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 4,
                column: "Password",
                value: "$2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 1,
                column: "Password",
                value: "2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 2,
                column: "Password",
                value: "2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 3,
                column: "Password",
                value: "2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 4,
                column: "Password",
                value: "2b$12$awJ4a2dN8LUijC/PiQ5F5.WoLxlBVevnrx/bMeRg60akMlUdSTiSG");
        }
    }
}
