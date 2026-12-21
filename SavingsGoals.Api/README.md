# SavingsGoals.Api

SavingsGoals.Api manages each customer's savings targets. It listens on port `6084`, stores goals in `Data/goals.db`, and calls Transactions.Api to debit or return money. All endpoints require a JWT with the `Customer` role.

## Endpoints

| Method and route | Behavior |
| --- | --- |
| `GET /api/goals/my` | Lists the signed-in customer's goals |
| `POST /api/goals` | Creates a savings goal |
| `POST /api/goals/{id}/add` | Adds money toward a goal |
| `POST /api/goals/auto-save` | Attempts the configured auto-save for each eligible goal |
| `DELETE /api/goals/{id}` | Closes a goal and returns its saved amount |

### Create a goal

```json
{
  "name": "Emergency fund",
  "icon": "🎯",
  "targetAmount": 20000,
  "autoSaveAmount": 500
}
```

`name` must be non-empty, `targetAmount` must be greater than zero, and `autoSaveAmount` cannot be negative. `icon` is optional and defaults to `🎯`.

### Add money and auto-save

`POST /api/goals/{id}/add` accepts `{ "amount": 500 }`. The goal must belong to the signed-in customer; amounts must be positive. The amount is capped at the remaining target. Completed goals cannot receive more money.

`POST /api/goals/auto-save` processes each incomplete goal with a positive `autoSaveAmount`. It returns a result string for each goal, including failures from the transactions service; a customer without eligible goals receives `No goal needs auto-save.`

### Close a goal

Closing a goal deletes it. If it has a saved balance, the service first asks Transactions.Api to credit that amount back to the customer's account. If the return fails, the goal is not deleted.

## Data and configuration

A goal stores `userId`, `name`, `icon`, `targetAmount`, `savedAmount`, `autoSaveAmount`, and `createdAt`. `isCompleted` is derived from saved and target amounts. Configure `ConnectionStrings__Db`, `TransactionsApi__BaseUrl`, and the shared JWT issuer, audience, and key. Scalar is available at `/scalar` in Development.
