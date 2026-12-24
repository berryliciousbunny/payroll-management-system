using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Migrations;

/// <inheritdoc />
public partial class _20261221135241_PayrollWorkflows : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ApprovedAt",
            table: "PayRuns",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "CorrectionOfId",
            table: "PayRuns",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CorrectionReason",
            table: "PayRuns",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "FinalisedAt",
            table: "PayRuns",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ComponentsJson",
            table: "PayLines",
            type: "text",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "EmployeeHistory",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                Change = table.Column<string>(type: "text", nullable: false),
                SnapshotJson = table.Column<string>(type: "text", nullable: false),
                RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmployeeHistory", x => x.Id);
                table.ForeignKey(
                    name: "FK_EmployeeHistory_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EmployeeHistory_Tenants_TenantId",
                    column: x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PayRuns_CorrectionOfId",
            table: "PayRuns",
            column: "CorrectionOfId");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeHistory_EmployeeId",
            table: "EmployeeHistory",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeHistory_TenantId",
            table: "EmployeeHistory",
            column: "TenantId");

        migrationBuilder.AddForeignKey(
            name: "FK_PayRuns_PayRuns_CorrectionOfId",
            table: "PayRuns",
            column: "CorrectionOfId",
            principalTable: "PayRuns",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_PayRuns_PayRuns_CorrectionOfId",
            table: "PayRuns");

        migrationBuilder.DropTable(
            name: "EmployeeHistory");

        migrationBuilder.DropIndex(
            name: "IX_PayRuns_CorrectionOfId",
            table: "PayRuns");

        migrationBuilder.DropColumn(
            name: "ApprovedAt",
            table: "PayRuns");

        migrationBuilder.DropColumn(
            name: "CorrectionOfId",
            table: "PayRuns");

        migrationBuilder.DropColumn(
            name: "CorrectionReason",
            table: "PayRuns");

        migrationBuilder.DropColumn(
            name: "FinalisedAt",
            table: "PayRuns");

        migrationBuilder.DropColumn(
            name: "ComponentsJson",
            table: "PayLines");
    }
}
