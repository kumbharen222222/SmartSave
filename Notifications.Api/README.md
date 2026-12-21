# Notifications.Api

Notifications.Api stores messages addressed to customers. It listens on port `6086` and uses `Data/notifications.db`.

## Endpoints

| Method and route | Role | Behavior |
| --- | --- | --- |
| `POST /api/notifications` | Service | Creates a notification for a user |
| `GET /api/notifications/my` | Customer | Lists the customer's 50 newest notifications |
| `PUT /api/notifications/read-all` | Customer | Marks all of the customer's unread notifications as read |

All routes require a JWT. The create endpoint is restricted to internal Service tokens and accepts:

```json
{
  "userId": 12,
  "message": "Your transfer was completed."
}
```

The user ID must be positive and the message non-empty. Customer reads are filtered by the authenticated user ID; clients cannot read another user's messages through these routes. `read-all` returns `204 No Content`.

## Data and configuration

Each notification stores `userId`, `message`, `isRead`, and `createdAt`. Configure `ConnectionStrings__Db` and the shared JWT issuer, audience, and signing key. Transactions.Api and Loans.Api send messages to this service. Scalar is available at `/scalar` in Development.
