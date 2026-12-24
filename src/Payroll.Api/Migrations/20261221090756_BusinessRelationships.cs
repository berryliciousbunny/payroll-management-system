using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Api.Migrations;

/// <inheritdoc />
public partial class _20261221090756_BusinessRelationships : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Payslips_EmployeeId",
            table: "Payslips",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_InvoiceId",
            table: "Payments",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_PayLines_EmployeeId",
            table: "PayLines",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequests_EmployeeId",
            table: "LeaveRequests",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequests_LeaveTypeId",
            table: "LeaveRequests",
            column: "LeaveTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveLedger_EmployeeId",
            table: "LeaveLedger",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveLedger_LeaveTypeId",
            table: "LeaveLedger",
            column: "LeaveTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveBalances_EmployeeId",
            table: "LeaveBalances",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_LeaveBalances_LeaveTypeId",
            table: "LeaveBalances",
            column: "LeaveTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_ClientId",
            table: "Invoices",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_InvoiceId",
            table: "InvoiceLines",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_ManagerId",
            table: "Employees",
            column: "ManagerId");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeComponents_EmployeeId",
            table: "EmployeeComponents",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeComponents_PayComponentId",
            table: "EmployeeComponents",
            column: "PayComponentId");

        migrationBuilder.CreateIndex(
            name: "IX_Compensations_EmployeeId",
            table: "Compensations",
            column: "EmployeeId");

        migrationBuilder.AddForeignKey(
            name: "FK_Clients_Tenants_TenantId",
            table: "Clients",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Compensations_Employees_EmployeeId",
            table: "Compensations",
            column: "EmployeeId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Compensations_Tenants_TenantId",
            table: "Compensations",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_EmployeeComponents_Employees_EmployeeId",
            table: "EmployeeComponents",
            column: "EmployeeId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_EmployeeComponents_PayComponents_PayComponentId",
            table: "EmployeeComponents",
            column: "PayComponentId",
            principalTable: "PayComponents",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_EmployeeComponents_Tenants_TenantId",
            table: "EmployeeComponents",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Employees_Employees_ManagerId",
            table: "Employees",
            column: "ManagerId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Employees_Tenants_TenantId",
            table: "Employees",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Holidays_Tenants_TenantId",
            table: "Holidays",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_InvoiceLines_Invoices_InvoiceId",
            table: "InvoiceLines",
            column: "InvoiceId",
            principalTable: "Invoices",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_InvoiceLines_Tenants_TenantId",
            table: "InvoiceLines",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Invoices_Clients_ClientId",
            table: "Invoices",
            column: "ClientId",
            principalTable: "Clients",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Invoices_Tenants_TenantId",
            table: "Invoices",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveBalances_Employees_EmployeeId",
            table: "LeaveBalances",
            column: "EmployeeId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveBalances_LeaveTypes_LeaveTypeId",
            table: "LeaveBalances",
            column: "LeaveTypeId",
            principalTable: "LeaveTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveBalances_Tenants_TenantId",
            table: "LeaveBalances",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveLedger_Employees_EmployeeId",
            table: "LeaveLedger",
            column: "EmployeeId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveLedger_LeaveTypes_LeaveTypeId",
            table: "LeaveLedger",
            column: "LeaveTypeId",
            principalTable: "LeaveTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveLedger_Tenants_TenantId",
            table: "LeaveLedger",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveRequests_Employees_EmployeeId",
            table: "LeaveRequests",
            column: "EmployeeId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveRequests_LeaveTypes_LeaveTypeId",
            table: "LeaveRequests",
            column: "LeaveTypeId",
            principalTable: "LeaveTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveRequests_Tenants_TenantId",
            table: "LeaveRequests",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_LeaveTypes_Tenants_TenantId",
            table: "LeaveTypes",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_PayComponents_Tenants_TenantId",
            table: "PayComponents",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_PayLines_Employees_EmployeeId",
            table: "PayLines",
            column: "EmployeeId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_PayLines_PayRuns_PayRunId",
            table: "PayLines",
            column: "PayRunId",
            principalTable: "PayRuns",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_PayLines_Tenants_TenantId",
            table: "PayLines",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Payments_Invoices_InvoiceId",
            table: "Payments",
            column: "InvoiceId",
            principalTable: "Invoices",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Payments_Tenants_TenantId",
            table: "Payments",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_PayRuns_Tenants_TenantId",
            table: "PayRuns",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Payslips_Employees_EmployeeId",
            table: "Payslips",
            column: "EmployeeId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Payslips_PayRuns_PayRunId",
            table: "Payslips",
            column: "PayRunId",
            principalTable: "PayRuns",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Payslips_Tenants_TenantId",
            table: "Payslips",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_TaxRules_Tenants_TenantId",
            table: "TaxRules",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Clients_Tenants_TenantId",
            table: "Clients");

        migrationBuilder.DropForeignKey(
            name: "FK_Compensations_Employees_EmployeeId",
            table: "Compensations");

        migrationBuilder.DropForeignKey(
            name: "FK_Compensations_Tenants_TenantId",
            table: "Compensations");

        migrationBuilder.DropForeignKey(
            name: "FK_EmployeeComponents_Employees_EmployeeId",
            table: "EmployeeComponents");

        migrationBuilder.DropForeignKey(
            name: "FK_EmployeeComponents_PayComponents_PayComponentId",
            table: "EmployeeComponents");

        migrationBuilder.DropForeignKey(
            name: "FK_EmployeeComponents_Tenants_TenantId",
            table: "EmployeeComponents");

        migrationBuilder.DropForeignKey(
            name: "FK_Employees_Employees_ManagerId",
            table: "Employees");

        migrationBuilder.DropForeignKey(
            name: "FK_Employees_Tenants_TenantId",
            table: "Employees");

        migrationBuilder.DropForeignKey(
            name: "FK_Holidays_Tenants_TenantId",
            table: "Holidays");

        migrationBuilder.DropForeignKey(
            name: "FK_InvoiceLines_Invoices_InvoiceId",
            table: "InvoiceLines");

        migrationBuilder.DropForeignKey(
            name: "FK_InvoiceLines_Tenants_TenantId",
            table: "InvoiceLines");

        migrationBuilder.DropForeignKey(
            name: "FK_Invoices_Clients_ClientId",
            table: "Invoices");

        migrationBuilder.DropForeignKey(
            name: "FK_Invoices_Tenants_TenantId",
            table: "Invoices");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveBalances_Employees_EmployeeId",
            table: "LeaveBalances");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveBalances_LeaveTypes_LeaveTypeId",
            table: "LeaveBalances");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveBalances_Tenants_TenantId",
            table: "LeaveBalances");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveLedger_Employees_EmployeeId",
            table: "LeaveLedger");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveLedger_LeaveTypes_LeaveTypeId",
            table: "LeaveLedger");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveLedger_Tenants_TenantId",
            table: "LeaveLedger");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveRequests_Employees_EmployeeId",
            table: "LeaveRequests");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveRequests_LeaveTypes_LeaveTypeId",
            table: "LeaveRequests");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveRequests_Tenants_TenantId",
            table: "LeaveRequests");

        migrationBuilder.DropForeignKey(
            name: "FK_LeaveTypes_Tenants_TenantId",
            table: "LeaveTypes");

        migrationBuilder.DropForeignKey(
            name: "FK_PayComponents_Tenants_TenantId",
            table: "PayComponents");

        migrationBuilder.DropForeignKey(
            name: "FK_PayLines_Employees_EmployeeId",
            table: "PayLines");

        migrationBuilder.DropForeignKey(
            name: "FK_PayLines_PayRuns_PayRunId",
            table: "PayLines");

        migrationBuilder.DropForeignKey(
            name: "FK_PayLines_Tenants_TenantId",
            table: "PayLines");

        migrationBuilder.DropForeignKey(
            name: "FK_Payments_Invoices_InvoiceId",
            table: "Payments");

        migrationBuilder.DropForeignKey(
            name: "FK_Payments_Tenants_TenantId",
            table: "Payments");

        migrationBuilder.DropForeignKey(
            name: "FK_PayRuns_Tenants_TenantId",
            table: "PayRuns");

        migrationBuilder.DropForeignKey(
            name: "FK_Payslips_Employees_EmployeeId",
            table: "Payslips");

        migrationBuilder.DropForeignKey(
            name: "FK_Payslips_PayRuns_PayRunId",
            table: "Payslips");

        migrationBuilder.DropForeignKey(
            name: "FK_Payslips_Tenants_TenantId",
            table: "Payslips");

        migrationBuilder.DropForeignKey(
            name: "FK_TaxRules_Tenants_TenantId",
            table: "TaxRules");

        migrationBuilder.DropIndex(
            name: "IX_Payslips_EmployeeId",
            table: "Payslips");

        migrationBuilder.DropIndex(
            name: "IX_Payments_InvoiceId",
            table: "Payments");

        migrationBuilder.DropIndex(
            name: "IX_PayLines_EmployeeId",
            table: "PayLines");

        migrationBuilder.DropIndex(
            name: "IX_LeaveRequests_EmployeeId",
            table: "LeaveRequests");

        migrationBuilder.DropIndex(
            name: "IX_LeaveRequests_LeaveTypeId",
            table: "LeaveRequests");

        migrationBuilder.DropIndex(
            name: "IX_LeaveLedger_EmployeeId",
            table: "LeaveLedger");

        migrationBuilder.DropIndex(
            name: "IX_LeaveLedger_LeaveTypeId",
            table: "LeaveLedger");

        migrationBuilder.DropIndex(
            name: "IX_LeaveBalances_EmployeeId",
            table: "LeaveBalances");

        migrationBuilder.DropIndex(
            name: "IX_LeaveBalances_LeaveTypeId",
            table: "LeaveBalances");

        migrationBuilder.DropIndex(
            name: "IX_Invoices_ClientId",
            table: "Invoices");

        migrationBuilder.DropIndex(
            name: "IX_InvoiceLines_InvoiceId",
            table: "InvoiceLines");

        migrationBuilder.DropIndex(
            name: "IX_Employees_ManagerId",
            table: "Employees");

        migrationBuilder.DropIndex(
            name: "IX_EmployeeComponents_EmployeeId",
            table: "EmployeeComponents");

        migrationBuilder.DropIndex(
            name: "IX_EmployeeComponents_PayComponentId",
            table: "EmployeeComponents");

        migrationBuilder.DropIndex(
            name: "IX_Compensations_EmployeeId",
            table: "Compensations");
    }
}
