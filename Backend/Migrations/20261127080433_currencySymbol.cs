using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MyApiProject.Migrations
{
    /// <inheritdoc />
    public partial class currencySymbol : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CurrencySymbol",
                table: "CurrencyRates",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CurrencySymbol", "Rate", "UpdatedAt" },
                values: new object[] { "€", 0.9116m, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CurrencySymbol", "Rate", "UpdatedAt" },
                values: new object[] { "$", 1.0970m, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CurrencySymbol", "Rate", "UpdatedAt" },
                values: new object[] { "£", 0.7630m, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CurrencySymbol", "Rate", "UpdatedAt" },
                values: new object[] { "$", 1.3106m, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CurrencySymbol", "Rate", "UpdatedAt" },
                values: new object[] { "₽", 82.0747m, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CurrencySymbol", "Rate", "UpdatedAt" },
                values: new object[] { "$", 0.01218m, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "CurrencySymbol", "Rate", "UpdatedAt" },
                values: new object[] { "JD", 0.7090m, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "CurrencySymbol", "Rate", "UpdatedAt" },
                values: new object[] { "$", 1.4104m, new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.InsertData(
                table: "CurrencyRates",
                columns: new[] { "Id", "CurrencySymbol", "FromCurrency", "Rate", "ToCurrency", "UpdatedAt" },
                values: new object[,]
                {
                    { 9, "⃁", "USD", 3.7500m, "SAR", new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 10, "$", "SAR", 0.2667m, "USD", new DateTime(2026, 11, 27, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DropColumn(
                name: "CurrencySymbol",
                table: "CurrencyRates");

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Rate", "UpdatedAt" },
                values: new object[] { 0.915m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Rate", "UpdatedAt" },
                values: new object[] { 1.093m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Rate", "UpdatedAt" },
                values: new object[] { 0.79m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Rate", "UpdatedAt" },
                values: new object[] { 1.266m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Rate", "UpdatedAt" },
                values: new object[] { 92.5m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Rate", "UpdatedAt" },
                values: new object[] { 0.011m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Rate", "UpdatedAt" },
                values: new object[] { 0.011m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.UpdateData(
                table: "CurrencyRates",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Rate", "UpdatedAt" },
                values: new object[] { 0.011m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });
        }
    }
}
