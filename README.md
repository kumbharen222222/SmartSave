# SmartSave

SmartSave is a local banking demo composed of six ASP.NET Core APIs, a YARP reverse-proxy gateway, a shared .NET library, and an Angular web client. The APIs use SQLite for local persistence and JWT bearer tokens for authentication.

## Project map

| Project | Responsibility | Documentation |
| --- | --- | --- |
| `Auth.Api` | Customer registration, sign-in, JWT issuance, and admin user listing | [Auth.Api README](./Auth.Api/README.md) |
| `Accounts.Api` | Customer bank accounts and balance changes | [Accounts.Api README](./Accounts.Api/README.md) |
| `Transactions.Api` | Deposits, withdrawals, transfers, and transaction history | [Transactions.Api README](./Transactions.Api/README.md) |
| `SavingsGoals.Api` | Savings goals, contributions, and auto-save | [SavingsGoals.Api README](./SavingsGoals.Api/README.md) |
| `Loans.Api` | Loan applications and admin decisions | [Loans.Api README](./Loans.Api/README.md) |
| `Notifications.Api` | Customer notifications | [Notifications.Api README](./Notifications.Api/README.md) |
| `Gateway` | Routes browser/API requests to the services | [Gateway README](./Gateway/README.md) |
| `SmartSave.Shared` | Shared JWT validation and service-token helpers | [SmartSave.Shared README](./SmartSave.Shared/README.md) |
| `smartsave-ui` | Angular customer and admin interface | [UI README](./smartsave-ui/README.md) |

## Architecture

```text
Angular UI (http://localhost:4200)
             |
             | /api/* (development proxy)
             v
YARP Gateway (http://localhost:6080)
  ├── /api/auth/*          -> Auth.Api           :6081
  ├── /api/accounts/*      -> Accounts.Api       :6082
  ├── /api/transactions/*  -> Transactions.Api   :6083
  ├── /api/goals/*         -> SavingsGoals.Api    :6084
  ├── /api/loans/*         -> Loans.Api          :6085
  └── /api/notifications/* -> Notifications.Api  :6086
```

Transactions calls Accounts to update balances and Notifications to alert customers. SavingsGoals calls Transactions when money is added, auto-saved, or returned on closure. Loans calls Transactions when an admin approves a loan and Notifications after a decision. Each API owns its database; there is no shared database or distributed transaction coordinator.

Loan applications include a customer-selected document checklist for ID proof, address proof, income proof, bank statement, and CIBIL report. The checklist records declarations only; files are not uploaded. Admins can reject an application with a reason. Customers can pay off all approved loans in one action by debiting their combined original principal; the demo does not track installments or accrued interest.

## Requirements

- .NET 10 SDK
- Node.js 20.19 or later and npm

## Run locally

From the repository root, copy the environment template, create a private JWT key, and install the UI packages:

```sh
cp .env.example .env
openssl rand -hex 32
npm --prefix smartsave-ui install
```

Put the generated key in `.env` as the value of `Jwt__Key`, and set a private `Admin__Password`. Keep `.env` private; it is ignored by Git. Then start all services and the UI together from the repository root:

```sh
set -a
. ./.env
set +a
dotnet run --project Auth.Api &
dotnet run --project Accounts.Api &
dotnet run --project Transactions.Api &
dotnet run --project SavingsGoals.Api &
dotnet run --project Loans.Api &
dotnet run --project Notifications.Api &
dotnet run --project Gateway &
npm --prefix smartsave-ui start &
wait
```

The processes share the terminal, so their logs may interleave. Keep it open while using the app at <http://localhost:4200>. Alternatively, source `.env` in each terminal before running a service, then run each `dotnet run --project ...` command and `npm start` in its own terminal. If a port is already in use, stop the existing process before starting another copy.

## Local accounts

On a new Auth database, the service creates `admin@smartsave.com` using the password in the untracked `Admin__Password` setting in `.env`. Set a unique password of at least 12 characters before starting a fresh database. Existing Auth databases are not reset or reseeded. Register a customer from the sign-in page; customer credentials are the ones entered during registration. The application stores password hashes, not recoverable plaintext passwords.

## API reference and development tools

In Development, each API exposes its OpenAPI document and Scalar reference at `/openapi/v1.json` and `/scalar` on its own port. For example, Auth is at <http://localhost:6081/scalar>. The gateway health endpoint is <http://localhost:6080/>.

All API routes, authorization requirements, and example request bodies are documented in the project README files linked above.

## Configuration and local data

Each API creates its SQLite database under that project's `Data/` directory on first startup. Connection strings and service URLs are in each project's `appsettings.json`. The database schema is currently initialized with EF Core `EnsureCreated`; schema evolution should use EF migrations before production use.

JWT signing keys and the admin seed password are not checked in. Configure a private key of at least 32 bytes using `Jwt__Key` for the gateway and every API. Issuer, audience, and key must match across services. Also configure HTTPS, production secrets storage, and production-grade persistence before exposing the application publicly.

## Build

```sh
dotnet build SmartSave.sln
cd smartsave-ui
npm run build
```

See each project's README for its responsibilities, routes, data, and service dependencies.
