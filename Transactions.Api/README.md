# Transactions.Api

Transactions.Api records account activity and coordinates balance changes with Accounts.Api. It listens on port `6083` and stores transaction history in `Data/transactions.db`. It calls Accounts.Api at `AccountsApi__BaseUrl` and Notifications.Api at `NotificationsApi__BaseUrl`.

All endpoints require a JWT. Customer actions are scoped to the authenticated customer; administrative history and internal system moves require Admin and Service roles respectively.

## Endpoints

| Method and route | Role | Behavior |
| --- | --- | --- |
| `GET /api/transactions/my` | Customer | Gets this customer's transactions, newest first |
| `GET /api/transactions` | Admin | Gets up to 100 newest transactions |
| `POST /api/transactions/deposit` | Customer | Credits the customer's account |
| `POST /api/transactions/withdraw` | Customer | Debits the customer's account |
| `POST /api/transactions/transfer` | Customer | Transfers funds to another account |
| `POST /api/transactions/system` | Service | Performs a trusted service-initiated balance move |

### Deposit and withdrawal

Both endpoints accept a positive amount and an optional note:

```json
{
  "amount": 2500.00,
  "note": "Monthly savings"
}
```

The customer must have an account. A missing account or invalid amount returns `400 Bad Request`. The saved transaction records the account number, transaction type, amount, balance after the operation, note, and timestamp. Debit transaction amounts are stored as negative values.

### Transfer

```json
{
  "toAccountNumber": "SS12345678",
  "amount": 500.00,
  "note": "Shared expenses"
}
```

The recipient account must exist and cannot belong to the sender. The service debits the sender and then credits the recipient. If recipient credit fails, it attempts to refund the sender; if both the transfer and refund fail, it returns `503 Service Unavailable` and the error requires support attention. Successful balance operations also send a notification.

### System move

`POST /api/transactions/system` accepts `userId`, `direction` (`credit` or `debit`), `amount`, `type`, and `note`. This endpoint is for service tokens and is used by SavingsGoals.Api and Loans.Api. It is not a customer-facing money operation.

## Dependencies and configuration

Balance changes are delegated to Accounts.Api; transaction notices are sent to Notifications.Api. Configure `AccountsApi__BaseUrl`, `NotificationsApi__BaseUrl`, `ConnectionStrings__Db`, and the shared JWT settings. Scalar is available at `/scalar` in Development.
