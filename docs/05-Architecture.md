# Architecture document

## Structure

The solution is a layered ASP.NET Core API with a PostgreSQL database. The source projects live under `../../payroll-skeleton/PayrollApi/src` relative to this document.

```mermaid
flowchart TD
  C[HTTP client / Swagger UI] --> A[Payroll.Api]
  A --> P[Payroll.Application]
  A --> I[Payroll.Infrastructure]
  I --> P
  P --> D[Payroll.Domain]
  I --> D
  I --> DB[(PostgreSQL)]
```

| Project | Responsibility |
| --- | --- |
| Payroll.Api | HTTP controllers, request handling, application startup and response mapping. |
| Payroll.Application | Use-case handlers, request and response types, shared rules and service interfaces. |
| Payroll.Domain | Entity definitions and domain enumerations. |
| Payroll.Infrastructure | EF Core persistence, migrations, audit recording, local storage and development email delivery. |
| Payroll.Tests | xUnit tests using an in-memory EF Core provider and test doubles. |

## Request flow

Controllers call application handlers. Handlers use application abstractions to access data and services. Infrastructure implements persistence with EF Core and Npgsql. The API maps handler outcomes to HTTP responses.

Tenant-owned entities have a tenant identifier. The database context applies tenant filtering and stamps new records. An interceptor records tracked changes in audit logs. The tenant record itself is stored separately from tenant-owned entities.

## Runtime

Docker Compose defines an API development container, PostgreSQL and a tools service for tests and migrations. The API container mounts the source tree and runs `dotnet watch`. Swagger UI is enabled in the development environment. No separate frontend application is present in the inspected source.

Employee, leave, payroll and invoice entities are present. Their user-facing controllers and complete workflows remain to be implemented.

## Country payroll architecture

CountryPayrollProfile selects a reviewed country and currency for each employee and year. The payroll service invokes the US or Vietnam calculation and stores itemised snapshots on pay lines. Runs and reports retain their currency. See [country payroll](14-US-Vietnam-Remote-Payroll.md).
