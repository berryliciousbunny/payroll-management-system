using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Migrations;

/// <inheritdoc />
public partial class _20261224075044_UnpaidLeaveRate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "UnpaidLeaveDayDivisor",
            table: "Tenants",
            type: "numeric(5,2)",
            precision: 5,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "UnpaidLeaveIncludesAllowances",
            table: "Tenants",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "UnpaidLeaveDayDivisor",
            table: "Tenants");

        migrationBuilder.DropColumn(
            name: "UnpaidLeaveIncludesAllowances",
            table: "Tenants");
    }
}
