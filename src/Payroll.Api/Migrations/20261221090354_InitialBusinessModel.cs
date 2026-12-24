using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Migrations;

/// <inheritdoc />
public partial class _20261221090354_InitialBusinessModel : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Clients",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Email = table.Column<string>(type: "text", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clients", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Compensations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                MonthlyBase = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Compensations", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "EmployeeComponents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                PayComponentId = table.Column<Guid>(type: "uuid", nullable: false),
                EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmployeeComponents", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Employees",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Number = table.Column<int>(type: "integer", nullable: false),
                FullName = table.Column<string>(type: "text", nullable: false),
                WorkEmail = table.Column<string>(type: "text", nullable: false),
                JobTitle = table.Column<string>(type: "text", nullable: false),
                Department = table.Column<string>(type: "text", nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                ManagerId = table.Column<Guid>(type: "uuid", nullable: true),
                Active = table.Column<bool>(type: "boolean", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Employees", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Holidays",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Holidays", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "InvoiceLines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                Description = table.Column<string>(type: "text", nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InvoiceLines", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Invoices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ClientId = table.Column<Guid>(type: "uuid", nullable: false),
                Number = table.Column<string>(type: "text", nullable: false),
                IssueDate = table.Column<DateOnly>(type: "date", nullable: false),
                DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                Total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                AmountPaid = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Invoices", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "LeaveBalances",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                LeaveTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                Balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveBalances", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "LeaveLedger",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                LeaveTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                Reference = table.Column<string>(type: "text", nullable: false),
                Delta = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveLedger", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "LeaveRequests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                LeaveTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                HalfDay = table.Column<bool>(type: "boolean", nullable: false),
                Days = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Reason = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<int>(type: "integer", nullable: false),
                DecisionComment = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveRequests", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "LeaveTypes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Paid = table.Column<bool>(type: "boolean", nullable: false),
                MonthlyAccrual = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                MaximumBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveTypes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PayComponents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Kind = table.Column<int>(type: "integer", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Taxable = table.Column<bool>(type: "boolean", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PayComponents", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PayLines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PayRunId = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                BaseAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Earnings = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Deductions = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Tax = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Insurance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Gross = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Net = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PayLines", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Payments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                PaidAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payments", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PayRuns",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                PayDate = table.Column<DateOnly>(type: "date", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                TotalGross = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                TotalNet = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PayRuns", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Payslips",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PayRunId = table.Column<Guid>(type: "uuid", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                Gross = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Deductions = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Net = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                GeneratedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payslips", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "TaxRules",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                BracketsJson = table.Column<string>(type: "text", nullable: false),
                InsuranceRate = table.Column<decimal>(type: "numeric(8,4)", precision: 8, scale: 4, nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TaxRules", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Tenants",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Slug = table.Column<string>(type: "text", nullable: false),
                Country = table.Column<string>(type: "text", nullable: false),
                Currency = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tenants", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Clients_TenantId",
            table: "Clients",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Compensations_TenantId",
            table: "Compensations",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeComponents_TenantId",
            table: "EmployeeComponents",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_TenantId",
            table: "Employees",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_TenantId_Number",
            table: "Employees",
            columns: new[] { "TenantId", "Number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Employees_TenantId_WorkEmail",
            table: "Employees",
            columns: new[] { "TenantId", "WorkEmail" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Holidays_TenantId",
            table: "Holidays",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Holidays_TenantId_Date",
            table: "Holidays",
            columns: new[] { "TenantId", "Date" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_TenantId",
            table: "InvoiceLines",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_TenantId",
            table: "Invoices",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_TenantId_Number",
            table: "Invoices",
            columns: new[] { "TenantId", "Number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_LeaveBalances_TenantId",
            table: "LeaveBalances",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveBalances_TenantId_EmployeeId_LeaveTypeId",
            table: "LeaveBalances",
            columns: new[] { "TenantId", "EmployeeId", "LeaveTypeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_LeaveLedger_TenantId",
            table: "LeaveLedger",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveLedger_TenantId_EmployeeId_LeaveTypeId_Reference",
            table: "LeaveLedger",
            columns: new[] { "TenantId", "EmployeeId", "LeaveTypeId", "Reference" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequests_TenantId",
            table: "LeaveRequests",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveTypes_TenantId",
            table: "LeaveTypes",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_PayComponents_TenantId",
            table: "PayComponents",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_PayLines_PayRunId_EmployeeId",
            table: "PayLines",
            columns: new[] { "PayRunId", "EmployeeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PayLines_TenantId",
            table: "PayLines",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_TenantId",
            table: "Payments",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_PayRuns_TenantId",
            table: "PayRuns",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Payslips_PayRunId_EmployeeId",
            table: "Payslips",
            columns: new[] { "PayRunId", "EmployeeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Payslips_TenantId",
            table: "Payslips",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_TaxRules_TenantId",
            table: "TaxRules",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_Tenants_Slug",
            table: "Tenants",
            column: "Slug",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Clients");

        migrationBuilder.DropTable(
            name: "Compensations");

        migrationBuilder.DropTable(
            name: "EmployeeComponents");

        migrationBuilder.DropTable(
            name: "Employees");

        migrationBuilder.DropTable(
            name: "Holidays");

        migrationBuilder.DropTable(
            name: "InvoiceLines");

        migrationBuilder.DropTable(
            name: "Invoices");

        migrationBuilder.DropTable(
            name: "LeaveBalances");

        migrationBuilder.DropTable(
            name: "LeaveLedger");

        migrationBuilder.DropTable(
            name: "LeaveRequests");

        migrationBuilder.DropTable(
            name: "LeaveTypes");

        migrationBuilder.DropTable(
            name: "PayComponents");

        migrationBuilder.DropTable(
            name: "PayLines");

        migrationBuilder.DropTable(
            name: "Payments");

        migrationBuilder.DropTable(
            name: "PayRuns");

        migrationBuilder.DropTable(
            name: "Payslips");

        migrationBuilder.DropTable(
            name: "TaxRules");

        migrationBuilder.DropTable(
            name: "Tenants");
    }
}
