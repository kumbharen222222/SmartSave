# SmartSave UI

The SmartSave UI is a single-page Angular application for customer banking tasks and administrator operations. It uses Angular 21 and sends API requests through the local YARP gateway.

## Requirements and startup

Use Node.js 20.19 or later and npm. From this directory:

```sh
npm install
npm start
```

Open <http://localhost:4200>. `ng serve` uses `proxy.conf.json` to forward `/api` requests to `http://localhost:6080`; the .NET APIs and gateway must also be running. For the full-stack startup command, see the repository [README](../README.md).

## Main screens and behavior

- `/login` signs in through `POST /api/auth/login`.
- `/register` creates a Customer through `POST /api/auth/register`.
- The customer dashboard supports account opening, transactions, savings goals, loan applications, and notifications.
- Loan applications include a checklist for ID proof, address proof, income proof, bank statement, and CIBIL report. Customers mark which documents they are providing; this demo does not upload files.
- Customers can pay off all approved loans in one action. The app debits the sum of original principal balances; it does not track installments or interest accrual.
- The admin dashboard lists users, accounts, transactions, and loan applications. Admins can inspect the checklist, approve pending applications, or reject them with a required reason. Customers can see rejection reasons on their loan list.

After login, the UI stores the returned session in browser `localStorage` under `smartsave.session`. The HTTP interceptor sends its JWT as a bearer token on API calls. Signing out clears this session. The backend remains responsible for authorization; hiding a UI section is not an authorization boundary.

## API client map

`src/app/core/banking-api.service.ts` centralizes requests to the gateway:

| Feature | API path prefix |
| --- | --- |
| Authentication | `/api/auth` |
| Accounts | `/api/accounts` |
| Transactions | `/api/transactions` |
| Savings goals | `/api/goals` |
| Loans | `/api/loans` |
| Notifications | `/api/notifications` |

The application expects JSON camel-case responses matching the interfaces in `src/app/core/models.ts`.

## Build and tests

```sh
npm run build
npm test
```

The `build` script produces the production bundle under `dist/`. `npm test` invokes the Angular CLI test runner. Generated source files are under `src/app`; shared authentication and API code is under `src/app/core`.

## Proxy configuration

Change `proxy.conf.json` if the gateway moves from port `6080`. The development proxy is not a production reverse proxy; deploy the built UI behind an appropriately configured web server or gateway.
