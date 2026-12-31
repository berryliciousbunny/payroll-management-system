# Business requirements document

## Purpose

Provide a company-based payroll workspace that reduces repeated data entry and gives payroll and HR teams a consistent record of employee, leave and payment activity.

## Stakeholders

| Stakeholder | Business need |
| --- | --- |
| Tenant administrator | Manage workspace members and their roles. |
| HR manager | Maintain employee and leave information. |
| Manager | Review leave requests for their team. |
| Payroll operator | Prepare and review payroll results and payslips. |
| Employee | Request leave and obtain personal payslips. |
| Finance team | Track client invoices and payments where invoicing is adopted. |

## Objectives and scope

| ID | Requirement | Success measure |
| --- | --- | --- |
| BR-01 | Maintain separate company workspaces. | A company’s users and records remain associated with that company. |
| BR-02 | Let administrators manage workspace membership. | Administrators can invite, list, change roles and deactivate users. |
| BR-03 | Maintain employee and compensation records. | HR can identify an employee and review effective compensation periods. |
| BR-04 | Track leave requests and balances. | Employees can submit requests and reviewers can record decisions. |
| BR-05 | Prepare payroll and issue payslips. | Reviewers can reconcile gross, deductions and net amounts for a pay period. |
| BR-06 | Retain a record of changes. | Recorded changes can be traced by entity and timestamp. |
| BR-07 | Support client invoicing when enabled. | Finance can track invoice totals and payments. |
| BR-08 | Let each company choose how unpaid leave reduces pay, including different rates for departments and countries. | Payroll uses the rate the company set for each person without manual adjustment. |

BR-01, BR-02 and change recording have supporting code. The remaining workflows have domain models or use-case descriptions and need end-to-end delivery. No quantified improvement targets have been supplied. Stakeholders should agree on baseline error rates and processing times before measuring benefits.

## Constraints and acceptance

Amounts use decimal values. Payroll and leave rules depend on the company’s jurisdiction and require business approval before production use. Acceptance should include a representative payroll period, leave scenarios and administrator workflows. Detailed legal and tax rules remain to be confirmed.

## US payroll tax workflow

The accountant needs to calculate and reconcile employee withholding and employer payroll taxes. Company-paid employee taxes require gross-up. See [UC16 and tax scope](13-US-Payroll-Taxes.md).

## Remote payroll

The company needs separate USD and VND payroll runs with reviewed country coverage and local tax calculations. See [UC17](14-US-Vietnam-Remote-Payroll.md).
