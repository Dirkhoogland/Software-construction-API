using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mobypark_api_v2.Migrations
{
    /// <inheritdoc />
    public partial class vehicleseeder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Vehicles",
                columns: new[] { "ID", "Color", "CreatedAt", "LicensePlate", "Make", "Model", "UserId", "Year" },
                values: new object[,]
                {
                    { 1, "Blue", new DateTime(2023, 3, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), "ALC-1001", "Toyota", "Corolla", 1, 2018 },
                    { 2, "White", new DateTime(2024, 6, 5, 0, 0, 0, 0, DateTimeKind.Unspecified), "ALC-1002", "Honda", "Civic", 1, 2020 },
                    { 3, "Gray", new DateTime(2022, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), "ALC-1003", "Ford", "Focus", 1, 2016 },
                    { 4, "Red", new DateTime(2024, 1, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), "BOB-2001", "Tesla", "Model 3", 2, 2021 },
                    { 5, "Black", new DateTime(2019, 7, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), "BOB-2002", "Volkswagen", "Golf", 2, 2015 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.DeleteData(
                table: "Vehicles",
                keyColumn: "ID",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Vehicles",
                keyColumn: "ID",
                keyValue: 5);
        }
    }
}
