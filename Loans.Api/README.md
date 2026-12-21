# Loans.Api

Loans.Api accepts customer loan applications and lets an administrator approve or reject pending applications. It listens on port `6085`, stores loans in `Data/loans.db`, calls Transactions.Api when a loan is approved, and calls Notifications.Api after a decision.

## Endpoints

| Method and route | Role | Behavior |
| --- | --- | --- |
| `POST /api/loans` | Customer | Submits a loan application |
| `GET /api/loans/my` | Customer | Lists the signed-in customer's applications |
| `GET /api/loans?status=Pending` | Admin | Lists applications, optionally filtered by status |
| `POST /api/loans/{id}/approve` | Admin | Approves a pending application |
| `POST /api/loans/{id}/reject` | Admin | Rejects a pending application with a reason |
| `POST /api/loans/payoff` | Customer | Pays the original principal of all approved loans in one debit |

All routes require a JWT. Admins can omit the `status` query parameter to list all applications.

### Submit an application

```json
{
  "amount": 50000,
  "months": 12,
  "purpose": "Education",
  "documentTypes": ["ID proof", "Income proof", "CIBIL report"]
}
```

Amount must be between ₹1,000 and ₹5,00,000, term between 3 and 60 months, purpose must be non-empty, and at least one valid document type must be selected. The allowed checklist is ID proof, address proof, income proof, bank statement, and CIBIL report. The API records all checklist entries and whether the customer marked each one as provided. This demo stores declarations only; it does not upload or retain document files.

A new application has `Pending` status. Admins see which checklist entries were marked provided and can review the application as a whole. The API calculates an estimated EMI using a 10% annual simple-interest rate; this demo calculation is not a lender's offer or a production amortization schedule.

### Admin decisions

Only a `Pending` application can be approved or rejected. Approval credits the loan amount to the customer's account through Transactions.Api, then marks the loan `Approved` and sends a notification. The customer needs an account for the credit to succeed. Rejection requires a reason of 1–1,000 characters, marks the application `Rejected`, saves the reason, and sends a notification.

Unknown IDs return `404 Not Found`; applications not in `Pending` status return `400 Bad Request`. Internal service availability can also prevent approval or notification delivery.

### Pay off all approved loans

`POST /api/loans/payoff` has no request body. It totals the original principal amounts of the customer's `Approved` loans and requests one debit for that amount through Transactions.Api. On success, the loans are marked `Paid` and the customer is notified. No installments, partial payments, or accrued interest are tracked; the customer's account must have enough balance for the full principal amount.

## Data and configuration

Loan records contain `userId`, `customerName`, `amount`, `months`, `purpose`, `emi`, `status`, and `createdAt`. Checklist states and rejection reasons are stored in related tables. Startup creates these auxiliary tables if they do not yet exist, including for databases created before the checklist feature. Configure `ConnectionStrings__Db`, `TransactionsApi__BaseUrl`, `NotificationsApi__BaseUrl`, and the shared JWT settings. Scalar is available at `/scalar` in Development.
