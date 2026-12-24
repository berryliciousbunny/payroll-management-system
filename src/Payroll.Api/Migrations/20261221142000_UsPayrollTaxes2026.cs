using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Migrations;

/// <inheritdoc />
public partial class _20261221142000_UsPayrollTaxes2026 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "UsTaxYear",
            table: "PayRuns",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TaxDetailJson",
            table: "PayLines",
            type: "text",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "EmployeeTaxProfiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                Year = table.Column<int>(type: "integer", nullable: false),
                FilingStatus = table.Column<int>(type: "integer", nullable: false),
                MultipleJobs = table.Column<bool>(type: "boolean", nullable: false),
                FederalExempt = table.Column<bool>(type: "boolean", nullable: false),
                SocialSecurityExempt = table.Column<bool>(type: "boolean", nullable: false),
                MedicareExempt = table.Column<bool>(type: "boolean", nullable: false),
                FutaExempt = table.Column<bool>(type: "boolean", nullable: false),
                AnnualOtherIncome = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                AnnualDeductions = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                AnnualCredits = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                ExtraWithholding = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Jurisdiction = table.Column<string>(type: "text", nullable: false),
                OpeningSocialSecurityWages = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                OpeningMedicareWages = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                OpeningFutaWages = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                OpeningOtherWages = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                AdditionalOverridesJson = table.Column<string>(type: "text", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmployeeTaxProfiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_EmployeeTaxProfiles_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EmployeeTaxProfiles_Tenants_TenantId",
                    column: x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TaxRemittances",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PayRunId = table.Column<Guid>(type: "uuid", nullable: false),
                TaxCode = table.Column<string>(type: "text", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                PaidDate = table.Column<DateOnly>(type: "date", nullable: false),
                Reference = table.Column<string>(type: "text", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TaxRemittances", x => x.Id);
                table.ForeignKey(
                    name: "FK_TaxRemittances_PayRuns_PayRunId",
                    column: x => x.PayRunId,
                    principalTable: "PayRuns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TaxRemittances_Tenants_TenantId",
                    column: x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UsTaxPolicies",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Year = table.Column<int>(type: "integer", nullable: false),
                EmployerPaysEmployeeTaxes = table.Column<bool>(type: "boolean", nullable: false),
                FutaCreditRate = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: false),
                AdditionalRulesJson = table.Column<string>(type: "text", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UsTaxPolicies", x => x.Id);
                table.ForeignKey(
                    name: "FK_UsTaxPolicies_Tenants_TenantId",
                    column: x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeTaxProfiles_EmployeeId",
            table: "EmployeeTaxProfiles",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeTaxProfiles_TenantId",
            table: "EmployeeTaxProfiles",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeTaxProfiles_TenantId_EmployeeId_Year",
            table: "EmployeeTaxProfiles",
            columns: new[] { "TenantId", "EmployeeId", "Year" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TaxRemittances_PayRunId",
            table: "TaxRemittances",
            column: "PayRunId");

        migrationBuilder.CreateIndex(
            name: "IX_TaxRemittances_TenantId",
            table: "TaxRemittances",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_TaxRemittances_TenantId_PayRunId_TaxCode",
            table: "TaxRemittances",
            columns: new[] { "TenantId", "PayRunId", "TaxCode" });

        migrationBuilder.CreateIndex(
            name: "IX_UsTaxPolicies_TenantId",
            table: "UsTaxPolicies",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_UsTaxPolicies_TenantId_Year",
            table: "UsTaxPolicies",
            columns: new[] { "TenantId", "Year" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EmployeeTaxProfiles");

        migrationBuilder.DropTable(
            name: "TaxRemittances");

        migrationBuilder.DropTable(
            name: "UsTaxPolicies");

        migrationBuilder.DropColumn(
            name: "UsTaxYear",
            table: "PayRuns");

        migrationBuilder.DropColumn(
            name: "TaxDetailJson",
            table: "PayLines");
    }
}
