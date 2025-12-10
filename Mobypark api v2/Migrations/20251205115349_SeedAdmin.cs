using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class SeedAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 1,
                columns: new[] { "Email", "Password", "Role", "Username" },
                values: new object[] { "admin@example.com", "$2a$11$jCAhlctuO08Ic3iexusxyeg/O8bg7KeeVbUcm483fRUsTTRJ6gTiy", "Admin", "Admin" });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 2,
                columns: new[] { "Email", "Password", "Username" },
                values: new object[] { "alice@example.com", "$2a$11$CUOGqZHZY2p9M32LldDIGuAup9phd/V7H4YxOkvPr3rIIKkusaRLG", "alice" });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "ID", "Email", "Password", "Role", "Username" },
                values: new object[,]
                {
                    { 3, "bob@example.com", "$2a$11$jv8nn.QrbASl6gP34wFMruPmdi0hegMo2wI5dKIpwKlNZvoYpe6eK", "Customer", "bob" },
                    { 4, "Mario@example.com", "$2a$11$AcW7y5zDu.wnbPihkdqWW.10PglULwyXWwucjE6.fCdTdq9lY6ygC", "Customer", "SuperMario" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 4);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 1,
                columns: new[] { "Email", "Password", "Role", "Username" },
                values: new object[] { "alice@example.com", "$2a$10$abcdefghijklmnopqrstuuabcdefghijklmnopqrstuuabcdefghijk", "Customer", "alice" });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "ID",
                keyValue: 2,
                columns: new[] { "Email", "Password", "Username" },
                values: new object[] { "bob@example.com", "$2a$10$abcdefghijklmnopqrstuuabcdefghijklmnopqrstuuabcdefghijk", "bob" });
        }
    }
}
