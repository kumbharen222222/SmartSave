# SmartSave.Shared

SmartSave.Shared is a .NET 10 class library used by the APIs and gateway. It centralizes JWT validation and helpers used to identify authenticated users and trusted internal services.

## JWT validation

`JwtSetup.AddSmartSaveJwt` configures bearer-token validation for issuer, audience, signing key, and expiration. It maps the `name` and `role` claims to ASP.NET identity and role authorization. The key must contain at least 32 UTF-8 bytes.

The claim contract used across services is:

| Claim | Meaning |
| --- | --- |
| `sub` | Numeric user ID for a customer/admin; service tokens use `0` |
| `name` | Display name or service name |
| `email` | User email when the token is issued by Auth.Api |
| `role` | `Customer`, `Admin`, or `Service` |

`ClaimsPrincipal.UserId()` parses the numeric `sub` claim and throws if it is missing or invalid.

## Service tokens

`ServiceToken.Create` creates a short-lived (one minute) JWT with the `Service` role for trusted internal API calls, such as Transactions.Api balance changes. It uses the same issuer, audience, and signing key as user tokens. Protect that key: any process with it can mint a token accepted by the services.

## Usage and configuration

The library is referenced by Auth.Api, Accounts.Api, Transactions.Api, SavingsGoals.Api, Loans.Api, Notifications.Api, and Gateway. Configure matching `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__Key` values in each host; no database is owned by this project.
