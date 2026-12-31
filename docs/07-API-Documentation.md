# API documentation

## Overview

The development Compose address is `http://localhost:5154`. Open `/swagger` in Development to browse operations. Requests and responses use JSON. User administration requires a tenant administrator session.

| Method and path | Request | Success |
| --- | --- | --- |
| GET `/health` | None | 200, status object |
| POST `/api/auth/login` | `tenantSlug`, `email`, `password` | 200, session details |
| POST `/api/auth/refresh` | `refreshToken` | 200, updated session details |
| POST `/api/auth/logout` | `refreshToken` | 204 |
| GET `/api/users` | Optional `search`, `role`, `status`, `page`, `pageSize` query parameters | 200, paged users |
| POST `/api/users/invitations` | `email`, `role`, optional `employeeId` | 201, user ID and invitation expiry |
| POST `/api/users/activate` | `token`, `password` | 204 |
| PUT `/api/users/{id}/role` | `role` | 200, updated user |
| POST `/api/users/{id}/deactivate` | None | 204 |

## Data examples

Login request fields can be supplied as JSON in Swagger.

```json
{"tenantSlug":"example","email":"admin@example.test","password":"<your password>"}
```

The login and refresh response contains `accessToken`, `accessTokenExpiresAt`, `refreshToken` and `refreshTokenExpiresAt`. Use the session as described by the development API interface.

```json
{"email":"colleague@example.test","role":"Employee"}
```

Roles are `PlatformAdmin`, `TenantAdmin`, `HrManager`, `Manager` and `Employee`. The user invitation and role operations cannot assign `PlatformAdmin`. User statuses are `Active`, `Invited` and `Deactivated`.

The user list is ordered by email. `page` defaults to 1 and `pageSize` defaults to 20 with a maximum of 100. The response includes `items`, `page`, `pageSize`, `totalCount` and `totalPages`. User items include `id`, `email`, `role`, `status`, `employeeId` and `lockoutEnd`.

## Errors

Validation failures return 400 with field errors. Other outcomes include 401 for an unavailable session or rejected credentials, 403 for denied operations, 404 for a missing user, 409 for conflicting changes and 423 for a locked account. Response details depend on the operation.

The preceding account endpoints describe the original payroll skeleton. The current app’s routes are listed in the [project README](../README.md).

## Current app sign-in endpoints

Signing in sets an HTTP-only session cookie. Every other `/api` route needs it and returns 401 without it, 403 when the role does not allow the request, and 404 for a company the person cannot open. The roles are `Employee`, `Employer` and `Admin`. See [roles](15-Workspace-Layouts.md).

| Method and path | Request | Result |
| --- | --- | --- |
| GET `/api/auth/status` | None | Whether setup is needed, and the signed-in person |
| POST `/api/auth/setup` | `email`, `fullName`, `password`, optional `setupCode` | First system administrator, once only |
| POST `/api/auth/sign-in` | `email`, `password` | Signed-in person |
| POST `/api/auth/sign-out` | None | Ends the session |
| POST `/api/auth/password` | `currentPassword`, `newPassword` | Changes the password and ends other sessions |
| GET, POST `/api/companies/{tenant}/accounts` | POST: `email`, `fullName`, `role`, optional `employeeId` | People with access, or a new person and temporary password |
| PUT, DELETE `/api/companies/{tenant}/accounts/{id}` | PUT: `role`, optional `employeeId` | Changes or removes access |
| POST `/api/companies/{tenant}/accounts/{id}/reset-password` | None | New temporary password |
| GET `/api/companies/{tenant}/my-workspace` | None | The signed-in employee's own records |

## Current app leave endpoints

Routes below are relative to `/api/companies/{tenant}`.

| Method and path | Request | Result |
| --- | --- | --- |
| POST `/leave-balances/credits` | `employeeId`, `leaveTypeId`, `days`, `reason` | Updated balance |
| POST `/leave-balances/{employee}/{type}/accrue?month=2026-12-01` | No body | Monthly accrual balance |
| POST `/leave-requests` | `employeeId`, `leaveTypeId`, `startDate`, `endDate`, `halfDay`, `reason` | Leave request |

Manual credits require a positive number with up to two decimal places and a reason of up to 500 characters. The resulting balance must not exceed the leave type’s maximum.

An insufficient balance returns HTTP 400 with `code` set to `insufficient_leave_balance`. The response includes `error`, `employeeId`, `leaveTypeId`, `employeeName`, `leaveTypeName`, `requestedDays`, `balanceDays`, `pendingDays`, `availableDays` and `shortfallDays`. Pending requests reserve days. Approval excludes the request being approved from that reservation.
# Current workflow endpoints

Routes are relative to `/api/companies/{tenant}`.

| Method and path | Purpose |
| --- | --- |
| PUT `/unpaid-leave-rate` | Set the company's `dayDivisor` (null for working days in the period) and `includeAllowances` |
| GET `/unpaid-leave-exceptions` | List the departments and countries that have their own unpaid leave rate |
| PUT `/unpaid-leave-exceptions` | Add or replace the rate for one `department` or one `country` (US or VN), with the same `dayDivisor` and `includeAllowances` |
| DELETE `/unpaid-leave-exceptions/{id}` | Remove a department or country rate |
| GET `/employee-history` | Read employee change snapshots |
| POST `/pay-runs/{id}/approve` | Approve a run in review |
| POST `/pay-runs/{id}/finalise` | Finalise an approved run |
| POST `/pay-runs/{id}/corrections` | Create a correction with reason and employee amount changes |
| GET `/payslips/{id}/pdf` | Download a payslip |
| POST `/leave-balances/adjustments` | Adjust days with a reason |
| POST `/leave-balances/carryover` | Apply an annual cap using employee, leave type, year and cap |
| GET `/reports` | Read payroll and leave summaries |
| GET `/exports/{kind}?format=xlsx` | Export employees, payroll or invoices. Use `csv` for CSV |
| GET `/notifications` | List pending leave and completed payroll updates |

## US payroll tax endpoints

All paths below are relative to /api/companies/{tenant}.

| Method | Path | Purpose |
| --- | --- | --- |
| POST | /us-tax-policies | Create or update a 2026 or 2027 policy |
| POST | /employee-tax-profiles | Create or update employee/year profile |
| GET | /us-tax-policies | List policies |
| GET | /employee-tax-profiles | List profiles |
| GET | /pay-runs/{id}/tax-liabilities | View calculated employee and employer liabilities and recorded payments |
| POST | /pay-runs/{id}/tax-remittances | Record an external payment with taxCode, amount, paidDate and reference |
| GET | /tax-remittances | List payment records |

See [US payroll taxes](13-US-Payroll-Taxes.md) for request field meanings and limitations. List endpoints are paginated.

## Cancel a pending run

POST /pay-runs/{id}/cancel accepts a reason and cancels a review or approved run. The cancelled record is retained and can be recalculated for the same period.

## US and Vietnam payroll API

POST and GET /country-payroll-profiles and /vietnam-tax-policies manage country decisions and Vietnam policies. POST /pay-runs accepts payrollCountry with US or VN. Compensation and component requests accept currency. Tax liability and remittance endpoints support both countries. See [request examples](14-US-Vietnam-Remote-Payroll.md).

## Country corrections

POST /pay-runs/{id}/country-corrections recalculates a same-year correction from saved inputs. See [tax validation and corrections](16-Tax-Validation-and-Corrections.md).

