# Ledgerly

A personal expense/income tracker. ASP.NET Core Web API backend with EF Core + ASP.NET Core Identity (JWT auth), React + TypeScript frontend with Redux Toolkit.

## Stack

- **Backend:** ASP.NET Core Web API (.NET 10), EF Core, ASP.NET Core Identity, JWT bearer auth, FluentValidation, Swashbuckle
- **Frontend:** React + TypeScript (Vite), Redux Toolkit, React Router, Axios, Recharts
- **Database:** SQL Server (dev instance: `ATLANTISDEV`, Windows/trusted authentication)
- **Tests:** xUnit + Moq (unit tests) and `WebApplicationFactory` + EF Core InMemory provider (integration tests)

## Project layout

```
Ledgerly.Api/            ASP.NET Core Web API
  Controllers/            Auth, Transactions, Categories, Dashboard
  Services/               Business logic (CRUD, balance calc, dashboard aggregation)
  Repositories/           EF Core data access, scoped per-user
  Models/                 EF entities (ApplicationUser, Transaction, Category)
  DTOs/                   Request/response contracts (never expose entities directly)
  Validators/             FluentValidation rules
  Middleware/             Centralized exception-handling middleware
  Data/                   DbContext, default category seed data, migrations

Ledgerly.Api.Tests/       xUnit test project
  Unit/Services/          Service-layer tests with mocked repositories (Moq)
  Integration/            WebApplicationFactory + EF Core InMemory controller tests

ledgerly-client/          React + TypeScript SPA
  src/api/                Axios client + per-resource API calls
  src/app/                Redux store + typed hooks
  src/features/           Redux slices (auth, transactions, categories, dashboard)
  src/pages/              Route-level pages
  src/components/         Shared components (layout, nav, route guard)
```

## Prerequisites

- .NET 10 SDK
- Node.js 20+ and npm
- A reachable SQL Server instance (dev setup uses `ATLANTISDEV` over Windows Authentication; LocalDB also works — see below)
- `dotnet-ef` CLI tool: `dotnet tool install --global dotnet-ef` (if not already installed)

## Backend setup

```bash
cd Ledgerly.Api
```

**1. Configure the connection string.**

`appsettings.json` currently points at the shared dev server:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=ATLANTISDEV;Database=LedgerlyDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

Every query is scoped by the authenticated user's ID, so a single shared database is safe for multiple developers/users. If you'd rather run against LocalDB instead, change `Server=ATLANTISDEV` to `Server=(localdb)\mssqllocaldb`.

**2. Configure the JWT signing secret.** This is never hardcoded in source. Use .NET user-secrets locally:

```bash
dotnet user-secrets init   # already done for this project, safe to re-run
dotnet user-secrets set "Jwt:Key" "<a-long-random-string-at-least-32-chars>"
```

In non-local environments (CI, staging, etc.), set the `Jwt__Key` environment variable instead. The API fails fast at startup if no key is configured.

**3. Apply migrations.**

```bash
dotnet ef database update
```

This creates the `LedgerlyDb` database (Identity tables, `Categories`, `Transactions`) and seeds the 12 default categories: Rent, Groceries, Transit, Mobile/Subscriptions, Dining Out, Shopping, Loan/EMI Payments, Tuition/Education, Transfers to Others, Salary, Tax Refunds/Benefits, Miscellaneous.

You can skip this step in local development — `Program.cs` calls `Database.Migrate()` automatically on startup when `ASPNETCORE_ENVIRONMENT=Development`.

**4. Run the API.**

```bash
dotnet run
```

By default this listens on `http://localhost:5244` (see `Properties/launchSettings.json` for the HTTPS profile). Swagger UI is available at `/swagger` in Development, with a "Bearer" auth button for testing authenticated endpoints.

## Frontend setup

```bash
cd ledgerly-client
cp .env.example .env   # adjust VITE_API_BASE_URL if your API runs on a different port
npm install
npm run dev
```

Open `http://localhost:5173`. The dev server proxies nothing — it calls the API directly at `VITE_API_BASE_URL` (defaults to `http://localhost:5244/api`), so CORS must allow `http://localhost:5173` (already configured in `appsettings.json` under `Cors:AllowedOrigins`).

## Running tests

```bash
dotnet test Ledgerly.Api.Tests/Ledgerly.Api.Tests.csproj
```

or, from the repo root, `dotnet test` runs both the API build and the test project via the solution file. Tests cover:

- Transaction CRUD, category-existence validation, and running-balance calculation (unit, mocked repositories)
- Category CRUD, duplicate-name and default-category protections (unit, mocked repositories)
- Dashboard monthly totals and category breakdown aggregation (unit)
- CSV import parsing/skip-row logic and date validation (unit)
- A live HTTP round trip through `AuthController`/`TransactionsController` using `WebApplicationFactory` against an EF Core InMemory database (integration)

## Importing historical transactions from a spreadsheet

The Transactions page has an "Import from CSV" button for bulk-loading historical data (e.g. from a Google Sheet) instead of entering it by hand:

1. In Google Sheets, export each month's tab as CSV (File → Download → Comma Separated Values). The importer expects columns named `Date`, `Category`, `Debit`, `Credit`, `Notes` (any extra columns are ignored); `Date` cells should look like `"7 Mar"` (day + abbreviated month, no year).
2. In the app, click **Import from CSV**, select one or more exported files (one upload batch = one year, since the year is supplied once per batch), and pick a payment method to apply to every imported row (the sheet format has no payment-method column).
3. Every imported row is filed under the **Miscellaneous** category — there's no per-row category mapping. The sheet's original `Category`/`Notes` text is preserved by folding it into the transaction's description (e.g. `"Nishanth — Bread and Cab money"`), so that context isn't lost even though the structured category becomes Miscellaneous. Recategorize individual transactions afterward via the normal edit form if needed.
4. Rows with a blank/unparseable date (e.g. a sheet's `Total` row) are skipped automatically; the import result shows exactly which rows were skipped and why. There's no automatic reconciliation against a sheet's "opening/closing balance" labels — the result's total debits/credits/net change are shown so you can eyeball that against the sheet yourself.
5. **Importing the same file twice creates duplicate transactions** — there's no de-duplication, so avoid re-uploading a file you've already imported.

## Notes

- All data is scoped per-user: every repository query filters by the authenticated user's ID extracted from the JWT, so users can only see/manage their own transactions and custom categories.
- Default categories (`IsDefault = true`) are shared across all users and cannot be renamed or deleted. Users can add/rename/delete their own custom categories, as long as no transaction references one being deleted.
- Running balance is always computed from the full transaction history (not just the currently filtered/paginated page), so it reflects the true account balance regardless of active filters.
