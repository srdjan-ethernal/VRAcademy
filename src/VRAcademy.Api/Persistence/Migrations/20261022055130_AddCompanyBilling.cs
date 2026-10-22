using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VRAcademy.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyBilling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BillingStatus",
                table: "Enrollments",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Unpaid");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PaidAt",
                table: "Enrollments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PriceCents",
                table: "Enrollments",
                type: "int",
                nullable: false,
                defaultValue: 2999);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StripeCheckoutExpiresAt",
                table: "Enrollments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StripeCheckoutSessionId",
                table: "Enrollments",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StripeCheckoutUrl",
                table: "Enrollments",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StripePaymentIntentId",
                table: "Enrollments",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_StripeCheckoutSessionId",
                table: "Enrollments",
                column: "StripeCheckoutSessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_StripeCheckoutSessionId",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "BillingStatus",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "PaidAt",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "PriceCents",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "StripeCheckoutExpiresAt",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "StripeCheckoutSessionId",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "StripeCheckoutUrl",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "StripePaymentIntentId",
                table: "Enrollments");
        }
    }
}
