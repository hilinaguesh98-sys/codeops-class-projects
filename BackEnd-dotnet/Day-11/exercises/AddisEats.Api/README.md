# AddisEats API authentication exercise

## Local setup

The API requires a JWT signing secret of at least 32 bytes. Keep it outside
source control. For local development, set a private User Secret:

```powershell
dotnet user-secrets init
dotnet user-secrets set "Jwt:SigningKey" "<private-random-key-of-at-least-32-bytes>"
```

The issuer and audience are non-secret values in `appsettings.json`. A missing
or short signing key prevents the application from starting.

## Seed accounts

At startup the in-memory user store seeds three accounts with Ethiopian mobile
numbers and the `Customer`, `Restaurant`, and `Courier` roles. Each seed
password is generated randomly, hashed with ASP.NET Core `PasswordHasher<User>`,
and discarded; no seed password or hash is returned or logged. Public
registration creates a `Customer` account. This exercise uses in-memory user
and refresh-token stores, so records are reset when the process restarts.

## Authentication and token behavior

- `POST /api/v1/auth/register` accepts an Ethiopian mobile number and password
  (12–128 characters). Its response contains only the user ID, mobile number,
  and role, never the password or password hash.
- `POST /api/v1/auth/login` issues a signed JWT access token valid for 15
  minutes and an opaque refresh token valid for 14 days.
- `POST /api/v1/auth/refresh` rotates the refresh token. The old token is
  revoked and its `ReplacedBy` value stores only the replacement token hash.
  Reuse of a revoked token returns `401`, records a replay warning without
  logging token or user data, and revokes remaining active refresh tokens for
  that user. A fresh login is therefore needed after replay detection.
- `POST /api/v1/auth/logout` revokes the presented refresh token. It does not
  revoke an already-issued stateless access token; that token remains usable
  until expiration (or the configured 30-second validation clock skew ends).
- Order endpoints require a bearer access token. JWT validation checks issuer,
  audience, signing key, and lifetime, with a 30-second clock skew. The
  authentication middleware runs before authorization.

The JWT contains only `sub` (opaque user ID), `role`, `jti` (token ID), `iat`
(issued-at), `nbf` (not-before), `exp` (expiry), `iss` (issuer), and `aud`
(audience). It deliberately omits the mobile number and password-related data.
JWT payloads are encoded, not encrypted. Do not send a live access token to an
external decoder; inspect its payload locally instead.

## Local verification and claim disclosure

The local API check confirmed that registration returns only `id`,
`ethiopianMobileNumber`, and `role`; an order request without a token returns
`401`; a successful refresh rotates the pair; reusing the old refresh token
returns `401` and invalidates the user's other active refresh tokens; and
logout returns `204` while the already-issued access token still returns `200`
for a protected order request. A temporary middleware-order reversal still
returned `401` for an unauthenticated order request because endpoint
authorization can invoke the default authentication handler itself; the final
pipeline keeps `UseAuthentication` before `UseAuthorization` so the principal
is established for downstream middleware as well.

For a customer inspecting their own access token, the claims have these
disclosure implications:

| Claim | Comfortable to show? | Reason |
| --- | --- | --- |
| `sub` | Not by default | It is an internal account identifier, even though it is opaque. |
| `role` | Yes | It describes the customer's application role. |
| `jti` | No | It is a token-specific identifier that could enable correlation. |
| `iat` | Yes | It only indicates when the token was issued. |
| `nbf` | Yes | It only indicates when the token becomes valid. |
| `exp` | Yes | It indicates when the token expires. |
| `iss` | Yes | It identifies the issuing API. |
| `aud` | Yes | It identifies the intended client audience. |

These are disclosure judgments, not authorization advice: possession of the
token itself grants access until expiry, so the complete token should never be
shared.
