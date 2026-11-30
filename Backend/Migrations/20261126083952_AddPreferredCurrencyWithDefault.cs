using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MyApiProject.Migrations
{
    /// <inheritdoc />
    public partial class AddPreferredCurrencyWithDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CurrencyRates",
                columns: new[] { "Id", "FromCurrency", "Rate", "ToCurrency", "UpdatedAt" },
                values: new object[,]
                {
                    { 7, "USD", 0.011m, "JOD", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 8, "JOD", 0.011m, "USD", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 8);
        }
    }
}
