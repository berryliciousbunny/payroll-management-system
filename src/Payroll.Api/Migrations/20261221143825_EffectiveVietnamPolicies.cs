using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Migrations;

/// <inheritdoc />
public partial class _20261221143825_EffectiveVietnamPolicies : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_VietnamTaxPolicies_TenantId_Year",
            table: "VietnamTaxPolicies");

        migrationBuilder.AddColumn<DateOnly>(
            name: "EffectiveFrom",
            table: "VietnamTaxPolicies",
            type: "date",
            nullable: false,
            defaultValue: new DateOnly(2026, 1, 1));

        migrationBuilder.AddColumn<string>(
            name: "CountryReviewJson",
            table: "PayLines",
            type: "text",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_VietnamTaxPolicies_TenantId_Year_EffectiveFrom",
            table: "VietnamTaxPolicies",
            columns: new[] { "TenantId", "Year", "EffectiveFrom" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_VietnamTaxPolicies_TenantId_Year_EffectiveFrom",
            table: "VietnamTaxPolicies");

        migrationBuilder.DropColumn(
            name: "EffectiveFrom",
            table: "VietnamTaxPolicies");

        migrationBuilder.DropColumn(
            name: "CountryReviewJson",
            table: "PayLines");

        migrationBuilder.CreateIndex(
            name: "IX_VietnamTaxPolicies_TenantId_Year",
            table: "VietnamTaxPolicies",
            columns: new[] { "TenantId", "Year" },
            unique: true);
    }
}
