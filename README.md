# HisobPro

HisobPro is being developed in stages. The first delivery focuses on Authentication, Business, Multi-Branch, Inventory, and POS. AI, Offline, and Mobile are deferred until these core flows are proven against a working database.

## Current server capabilities

- ASP.NET Core Identity registration, email confirmation, login, password recovery, refresh tokens, and account profile/password changes.
- Business creation, member join by expiring 8-digit invitation code, membership roles, and deactivation.
- Branch creation, assignment of branch roles, and branch deactivation without deleting history. Each new business starts with a retail branch and a central warehouse.
- Business product catalog and per-branch inventory balances, with append-only stock movements and stock transfers.
- POS sale completion with server-calculated prices, payment validation, stock checks, SQL transactions, row-version concurrency, and idempotency keys.
- Responsive POS, inventory, and finance screens at `/pos`, `/inventory`, and `/finance`, including branch access assignment, stock receipt/adjustment/transfer, expense entry and cancellation, and printable sale receipts.

The current delivery exposes these workflows as APIs. In Development, the app checks for and applies pending EF Core migrations when it starts. The first request to the database can take a little longer while schema updates finish; migration failures are written to the application output with the database error. In production, apply the reviewed SQL migration script before starting the new app version.

## Development

The checked-in development connection string uses SQL Server LocalDB. Start SQL Server/LocalDB before launching the app. It applies pending migrations automatically in Development. To apply them manually instead, run:

```powershell
dotnet ef database update --project src/HisobPro.Infrastructure/HisobPro.Infrastructure.csproj --startup-project src/HisobPro.Web/HisobPro.Web.csproj
```

Run the end-to-end integration scenario with:

```powershell
dotnet test tests/HisobPro.IntegrationTests/HisobPro.IntegrationTests.csproj
```

The integration test requires SQL Server LocalDB. It creates a uniquely named temporary database, verifies it is using that database before writing, and drops it when the run ends.

Build in restricted Windows environments with:

```powershell
dotnet build HisobPro.slnx --no-restore -m:1 -nr:false -p:MSBuildEnableWorkloadResolver=false
```

Registration and password reset emails are written to `src/HisobPro.Web/App_Data/dev-email-outbox/` in Development. Those files contain one-time links and are excluded from source control. Keep this folder private and delete old messages after use.

The migration checks existing product names/SKUs, business names, Identity IDs, duplicate memberships, and negative legacy stock before tightening columns or adding unique indexes. It creates a retail branch and central warehouse for each existing business, promotes the recorded owner membership, and copies legacy `Products.StockQuantity` into the retail branch with opening-movement records. The legacy column remains in place; live balances use `BranchInventories`. If a preflight check fails, fix the named data issue and rerun the migration.

## Authentication API

Identity routes are under `/api/auth`:

- `POST /register`, `POST /login`, `POST /refresh`
- `GET /confirmEmail`, `POST /resendConfirmationEmail`
- `POST /forgotPassword`, `POST /resetPassword`
- `GET /profile`, `PUT /profile`, `POST /profile/change-password`

Email confirmation is required before login. Use a strong password that meets the configured Identity policy. Identity requests are rate-limited by client IP.

## Core API flow

1. Register at `/api/auth/register` and confirm the email using the local outbox message.
2. Log in at `/api/auth/login`; use the returned bearer token in `Authorization: Bearer <token>`.
3. Create a business with `POST /api/businesses`. The response includes its initial branch and an invitation code; the code is shown once and expires after two days.
4. Manage branches at `/api/businesses/{businessId}/branches` and members at `/api/businesses/{businessId}/members`.
5. Manage the business product catalog at `/api/businesses/{businessId}/products`.
6. Receive or adjust stock at `/api/businesses/{businessId}/branches/{branchId}/inventory/receive` or `/adjust`. Use `/transfers` to move stock between branches.
7. Complete a sale at `/api/businesses/{businessId}/branches/{branchId}/sales` and send a unique `Idempotency-Key` header. Send product IDs and quantities; the server reads the current prices and checks the stock.
8. Create product categories at `/api/businesses/{businessId}/categories` after the category migration is applied.
9. Record sale receipts and supplier payments from the Bank and Cash page. Sales and purchases may be paid in parts; the page shows the remaining amounts.
10. View finance totals at `/api/businesses/{businessId}/finance/summary` and record/list/void expenses under `/api/businesses/{businessId}/finance/expenses`. The operating result subtracts recorded expenses from sales revenue; it is not net profit because cost of goods, tax, refunds, and unpaid balances are not included.

## Production settings

Provide secrets through the hosting environment or a secret manager, not source control:

- `ConnectionStrings__DefaultConnection`
- `DataProtection__KeysDirectory` (persistent directory with restricted access)
- `DataProtection__CertificatePath` and `DataProtection__CertificatePassword` (certificate used to encrypt the persisted Data Protection keys)
- `Email__SmtpHost`, `Email__SmtpPort`, `Email__Username`, `Email__Password`, `Email__FromAddress`, `Email__EnableSsl=true`
- `ForwardedHeaders__KnownProxies__0` (and subsequent indices, if deployed behind a trusted reverse proxy)

The app refuses to start outside Development when persistent, encrypted Data Protection keys or SMTP email settings are missing. Keep the key directory on durable storage with restricted access, and rotate/store the certificate password through the deployment platform's secret manager.
