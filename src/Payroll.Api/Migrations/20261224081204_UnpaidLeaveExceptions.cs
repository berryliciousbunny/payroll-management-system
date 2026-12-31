using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Migrations;

/// <inheritdoc />
public partial class _20261224081204_UnpaidLeaveExceptions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UnpaidLeaveExceptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Department = table.Column<string>(type: "text", nullable: false),
                Country = table.Column<string>(type: "text", nullable: false),
                DayDivisor = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                IncludesAllowances = table.Column<bool>(type: "boolean", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UnpaidLeaveExceptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_UnpaidLeaveExceptions_Tenants_TenantId",
                    column: x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UnpaidLeaveExceptions_TenantId",
            table: "UnpaidLeaveExceptions",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_UnpaidLeaveExceptions_TenantId_Department_Country",
            table: "UnpaidLeaveExceptions",
            columns: new[] { "TenantId", "Department", "Country" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UnpaidLeaveExceptions");
    }
}
