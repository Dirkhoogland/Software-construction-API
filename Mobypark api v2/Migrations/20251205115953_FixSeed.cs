using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class FixSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 1,
                column: "Password",
                value: "$2a$11$jCAhlctuO08Ic3iexusxyeg/O8bg7KeeVbUcm483fRUsTTRJ6gTiy");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 2,
                column: "Password",
                value: "$2a$11$CUOGqZHZY2p9M32LldDIGuAup9phd/V7H4YxOkvPr3rIIKkusaRLG");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 3,
                column: "Password",
                value: "$2a$11$jv8nn.QrbASl6gP34wFMruPmdi0hegMo2wI5dKIpwKlNZvoYpe6eK");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 4,
                column: "Password",
                value: "$2a$11$AcW7y5zDu.wnbPihkdqWW.10PglULwyXWwucjE6.fCdTdq9lY6ygC");
        }
    }
}
