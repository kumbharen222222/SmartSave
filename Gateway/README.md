# Gateway

Gateway is the YARP reverse proxy for browser-to-API traffic. It listens on `http://localhost:6080` in the local `http` profile. The Angular development server forwards `/api` requests here.

## Routes

| Path | Destination |
| --- | --- |
| `/api/auth/{**catch-all}` | Auth.Api at `http://localhost:6081/` |
| `/api/accounts/{**catch-all}` | Accounts.Api at `http://localhost:6082/` |
| `/api/transactions/{**catch-all}` | Transactions.Api at `http://localhost:6083/` |
| `/api/goals/{**catch-all}` | SavingsGoals.Api at `http://localhost:6084/` |
| `/api/loans/{**catch-all}` | Loans.Api at `http://localhost:6085/` |
| `/api/notifications/{**catch-all}` | Notifications.Api at `http://localhost:6086/` |

The gateway health endpoint is `GET /` and returns the service name and `healthy` status. Service-specific authorization remains enforced by each API; the gateway also applies its configured authorization policy to non-auth routes.

## Local API documentation

OpenAPI/Scalar references are served by each API directly in the Development environment. The gateway itself does not aggregate these references.

## Configuration

Routes, authorization policy, and upstream addresses are in `appsettings.json` under `ReverseProxy`. The gateway validates JWT bearer tokens using the same issuer, audience, and signing key as the APIs; configure `Jwt__Issuer`, `Jwt__Audience`, and a private `Jwt__Key` consistently for every service. The signing key is supplied through environment configuration and is not checked in.
