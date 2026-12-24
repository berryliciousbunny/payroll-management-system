using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Migrations;

/// <inheritdoc />
public partial class _20261221143324_CountryPayrollUSVietnam : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Currency",
            table: "PayRuns",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PayrollCountry",
            table: "PayRuns",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Currency",
            table: "PayComponents",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Currency",
            table: "Compensations",
            type: "text",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "CountryPayrollProfiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                Year = table.Column<int>(type: "integer", nullable: false),
                Country = table.Column<string>(type: "text", nullable: false),
                WorkCountry = table.Column<string>(type: "text", nullable: false),
                TaxCountry = table.Column<string>(type: "text", nullable: false),
                Currency = table.Column<string>(type: "text", nullable: false),
                SingleJurisdictionConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                CrossBorder = table.Column<bool>(type: "boolean", nullable: false),
                ReviewReference = table.Column<string>(type: "text", nullable: false),
                VietnamResident = table.Column<bool>(type: "boolean", nullable: false),
                VietnamDependents = table.Column<int>(type: "integer", nullable: false),
                VietnamInsuranceSalary = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                VietnamCoveredCodesJson = table.Column<string>(type: "text", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CountryPayrollProfiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_CountryPayrollProfiles_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CountryPayrollProfiles_Tenants_TenantId",
                    column: x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "VietnamTaxPolicies",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Year = table.Column<int>(type: "integer", nullable: false),
                EmployerPaysIncomeTax = table.Column<bool>(type: "boolean", nullable: false),
                ContributionsJson = table.Column<string>(type: "text", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VietnamTaxPolicies", x => x.Id);
                table.ForeignKey(
                    name: "FK_VietnamTaxPolicies_Tenants_TenantId",
                    column: x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CountryPayrollProfiles_EmployeeId",
            table: "CountryPayrollProfiles",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_CountryPayrollProfiles_TenantId",
            table: "CountryPayrollProfiles",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_CountryPayrollProfiles_TenantId_EmployeeId_Year",
            table: "CountryPayrollProfiles",
            columns: new[] { "TenantId", "EmployeeId", "Year" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_VietnamTaxPolicies_TenantId",
            table: "VietnamTaxPolicies",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_VietnamTaxPolicies_TenantId_Year",
            table: "VietnamTaxPolicies",
            columns: new[] { "TenantId", "Year" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CountryPayrollProfiles");

        migrationBuilder.DropTable(
            name: "VietnamTaxPolicies");

        migrationBuilder.DropColumn(
            name: "Currency",
            table: "PayRuns");

        migrationBuilder.DropColumn(
            name: "PayrollCountry",
            table: "PayRuns");

        migrationBuilder.DropColumn(
            name: "Currency",
            table: "PayComponents");

        migrationBuilder.DropColumn(
            name: "Currency",
            table: "Compensations");
    }
}
