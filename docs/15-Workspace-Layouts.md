# Sign-in, roles and workspaces

Everyone signs in with an email and password. The server checks each request against the person's role in that company, so hiding a button is never the only protection.

## Roles

| Role | Can see | Can change |
| --- | --- | --- |
| Employee | Their own employee record, leave and payslips, plus company holidays and leave types | Request leave and cancel their own pending requests |
| Employer | Everything in the company except sign-in access | Employees, leave, compensation, pay runs, tax payments, clients and invoices |
| Administrator | Everything in the company | Everything an Employer can, plus sign-in access, tax rules, leave types, holidays and unpaid leave rates |
| System administrator | Every company | Everything, including new companies |

A person can have a different role in each company. A company they have no role in is reported as not found.

## First start

When no accounts exist, the app asks for the first system administrator. In Development it asks straight away. In any other environment it also asks for a setup code, which the server writes to its log. Set `SetupCode` in the configuration to choose the code yourself.

## Add a person

1. Open **Sign-in access** and select **Add person**.
2. Enter their name and email, then choose a role. The Employee role needs a linked employee record.
3. Pass the temporary password on privately. It is shown once, and they must replace it when they first sign in.

Open a person to change their role, reset their password or remove their access. You cannot change your own role or remove yourself. Only a system administrator can add an account that belongs to another company, or reset the password of someone who also has access to companies you do not administer.

## Passwords and sessions

- Passwords need at least 12 characters and are stored only as salted hashes.
- Five wrong passwords lock an account for 15 minutes. A password reset unlocks it.
- A session ends after two hours without use, after 12 hours in total, when the person signs out, or when their password changes.

If no administrator can sign in, run this where the app runs. It prints a temporary password.

~~~powershell
docker compose exec api dotnet Payroll.Api.dll reset-password you@example.com
~~~

## Running beyond your own computer

Serve the app over HTTPS, set `ASPNETCORE_ENVIRONMENT` to `Production`, and set `ASPNETCORE_FORWARDEDHEADERS_ENABLED` to `true` when a proxy handles HTTPS so the session cookie is marked secure.
