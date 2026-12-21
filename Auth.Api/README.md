# Auth.Api

Auth.Api handles customer registration, sign-in, JWT creation, and the admin-only customer directory. It listens on `http://localhost:6081` in the local `http` launch profile and stores users in `Data/auth.db`.

## Authentication

Registration and login are anonymous. Successful requests return a bearer token and the user's summary. Send that token on protected routes:

```http
Authorization: Bearer <token>
```

Tokens are issued for two hours. The `role` claim is `Customer` for a new registration and `Admin` for the seeded administrator. All services validate tokens with the shared issuer, audience, and signing key.

## Endpoints

| Method and route | Access | Behavior |
| --- | --- | --- |
| `POST /api/auth/register` | Anonymous | Creates a Customer and returns a login response |
| `POST /api/auth/login` | Anonymous | Verifies credentials and returns a login response |
| `GET /api/auth/users` | Admin | Lists user summaries without password hashes |

### Register

```json
{
  "name": "Asha Patel",
  "email": "asha@example.com",
  "password": "example-password"
}
```

Names and emails must be non-empty; passwords must contain at least six characters. Email is trimmed and normalized to lowercase. Duplicate emails return `409 Conflict`; invalid input returns `400 Bad Request`. The password is stored as an ASP.NET Identity password hash.

### Login response

```json
{
  "token": "<jwt>",
  "userId": 2,
  "name": "Asha Patel",
  "email": "asha@example.com",
  "role": "Customer"
}
```

Invalid credentials return `401 Unauthorized`. `GET /api/auth/users` returns `id`, `name`, `email`, `role`, and `createdAt` for each user.

## Administrator seed

At startup, Auth.Api creates the SQLite schema. If the Users table is empty, it inserts an administrator:

- Email: `admin@smartsave.com`
- Password: set through the local `Admin__Password` environment variable

The seed requires a password of at least 12 characters and runs only when there are no users. It does not reset or replace an existing administrator. Keep the password out of source control and use a separate credential in production.

## Configuration

Set `ConnectionStrings__Db` to change the database path. JWT settings are `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__Key`; the signing key must be at least 32 UTF-8 bytes and must match the other services. OpenAPI and Scalar are enabled only in Development.
