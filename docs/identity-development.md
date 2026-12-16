# Identity Development Setup

The API creates the `Student`, `Staff`, and `Administrator` roles during startup
after the Identity migration has been applied. It does not expose public account
registration. The only authentication endpoint is `POST /api/auth/login`.

Development demo accounts are created only when both email and password are
present in ASP.NET Core User Secrets. Accounts under `Students` always receive
the `Student` role, accounts under `Staff` always receive the `Staff` role, and
the `Administrators` account always receives the `Administrator` role. Callers
cannot request a role.

Set local values without adding them to source control:

```sh
dotnet user-secrets set "Identity:DemoAccounts:Students:Student01:Email" "student01@example.test" --project src/KcauRsm.API
dotnet user-secrets set "Identity:DemoAccounts:Students:Student01:Password" "<unique-development-password>" --project src/KcauRsm.API
dotnet user-secrets set "Identity:DemoAccounts:Staff:Ict:Email" "ict.staff@example.test" --project src/KcauRsm.API
dotnet user-secrets set "Identity:DemoAccounts:Staff:Ict:Password" "<unique-development-password>" --project src/KcauRsm.API
dotnet user-secrets set "Identity:DemoAccounts:Administrators:Primary:Email" "administrator@example.test" --project src/KcauRsm.API
dotnet user-secrets set "Identity:DemoAccounts:Administrators:Primary:Password" "<unique-development-password>" --project src/KcauRsm.API
```

Use separate email addresses and strong, unique passwords for each account.
Add further accounts by using additional child keys under `Students` or `Staff`
(for example `Student02` or `Finance`).
When an account already exists, startup verifies its password and exact role;
it does not reset the password or change role assignments. Remove the local
secret values when demo accounts are no longer needed.

Apply the Identity migration to the configured PostgreSQL database before
starting the API. Startup creates roles and optional development users, but it
does not apply database migrations automatically.
