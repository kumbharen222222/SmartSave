# Accounts.Api

Accounts.Api owns customer bank accounts and their balances. Its local HTTP port is `6082`; SQLite data is stored in `Data/accounts.db`.

All routes require a valid JWT. Customer routes operate on the authenticated customer's account. Admin and internal service operations require their respective roles.

## Endpoints

| Method and route | Role | Behavior |
| --- | --- | --- |
| `POST /api/accounts/open` | Customer | Opens one account for the signed-in customer |
| `GET /api/accounts/my` | Customer | Gets the signed-in customer's account |
| `GET /api/accounts` | Admin | Lists accounts ordered by descending balance |
| `GET /api/accounts/by-user/{userId}` | Service | Finds an account by customer ID |
| `GET /api/accounts/by-number/{number}` | Service | Finds an account by account number |
| `POST /api/accounts/{number}/credit` | Service | Adds funds to an account |
| `POST /api/accounts/{number}/debit` | Service | Removes funds from an account |

### Open an account

`POST /api/accounts/open` has no request body. It creates an account with a zero balance and a generated `SS` account number. Each customer can open only one account; another request returns `409 Conflict`.

`GET /api/accounts/my` returns `404 Not Found` until the customer opens an account.

### Internal balance changes

Credit and debit endpoints accept:

```json
{ "amount": 1250.00 }
```

The amount must be greater than zero, and a debit cannot take the balance below zero. Invalid amounts or insufficient funds return `400 Bad Request`; an unknown account returns `404 Not Found`. These endpoints are intended for trusted service-to-service calls, not direct customer use.

## Data model

An account contains `id`, `userId`, `accountNumber`, `holderName`, `balance`, and `createdAt`. Account records are stored in this service's SQLite database; the user identity is the ID from Auth.Api.

## Configuration

`ConnectionStrings__Db` selects the SQLite file. JWT issuer, audience, and signing key must match Auth.Api and the gateway. OpenAPI and Scalar are available at `/scalar` in Development.
