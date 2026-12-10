# Security review

## Scope and checklist

- [x] Reviewed every controller action, request DTO, authorization handler,
  authentication service, configuration source, and middleware in this API.
- [x] Protected resource ownership comes from the authenticated `sub` claim.
  Roles, restaurant ownership, and verification state are issued only from
  server-managed user records; callers cannot submit them in request bodies.
- [x] Menu item IDs are allocated by the server, menu prices come from the
  `Menu:NewItemPriceEtb` setting, and order totals are calculated from stored
  menu prices. No monetary value is accepted in a request body.
- [x] Order creation accepts `restaurantId` as a query resource selector, not
  as body data. Order bodies contain only a delivery address and selected menu
  item IDs/quantities. Authenticated customer identity comes from the token.
- [x] Registration and login accept the profile identifiers and credentials
  needed to create/authenticate an account; registration always assigns the
  Customer role. These fields cannot set the identity or role of an existing
  authenticated principal.
- [x] Kestrel and IIS request bodies are capped at 64 KiB. Form values and
  model-bound collections also have explicit limits.
- [x] Restaurant/menu pages are capped at 100 items and page number 10,000.
  Restaurant search accepts at most 10 area filters, each at most 50
  characters. An order accepts at most 20 distinct menu items and 20 total
  units. Menu storage is capped at 100 items and in-memory order storage at
  10,000 orders.
- [x] CORS accepts only explicit HTTP(S) origins from `Cors:AllowedOrigins`;
  wildcard origins and URL paths are rejected during startup.
- [x] HSTS is enabled in every non-Development environment with a one-year
  max-age. It is emitted only over HTTPS.
- [x] Response headers include `X-Content-Type-Options: nosniff`,
  `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, and a restrictive
  `Content-Security-Policy`. `Permissions-Policy` is also set.
- [x] The Kestrel `Server` header is disabled and the response middleware
  removes any remaining `Server` header.
- [x] Authentication routes are limited to 10 requests/minute/IP and order
  routes to 30 requests/minute/IP. Rejections return 429 and a `Retry-After`
  header.
- [x] JWT signing key and Admin API key are required from external
  configuration/User Secrets and are not present in application settings.
  Current source contains no inline JWT signing key; the repository-history
  search found no committed signing-key setting/value, so no signing-key
  rotation was indicated.
- [x] Removed the previously hard-coded demonstration Admin API key. The
  application now requires a new `Admin:ApiKey` value of at least 32 bytes and
  compares it in constant time.
- [x] Verified build, role/resource checks, CORS behavior, body-size rejection,
  security headers, and rate-limit `Retry-After` behavior locally.
- [x] Confirmed generated OpenAPI documents the protected endpoint responses
  and does not expose server-owned menu IDs/prices or order identity,
  restaurant, or total fields in request schemas.

## Verification evidence

- `dotnet build` completed with zero warnings and zero errors.
- A 65,537-byte request body returned `413 REQUEST_TOO_LARGE`, not `500`.
- The 11th authentication request in a rate-limit window returned `429` with
  `Retry-After: 60`.
- An unauthenticated order read returned `401`; the 31st order request in the
  same window returned `429` with `Retry-After: 60`.
- A Production HTTPS response for a non-localhost test hostname included
  `Strict-Transport-Security: max-age=31536000`, the required security
  headers, and no `Server` header. ASP.NET Core's default HSTS middleware
  intentionally omits the header for localhost.
- The refreshed OpenAPI document includes the applicable `401`, `403`, `413`,
  and `429` responses.

The request selectors `restaurantId` and `MenuItemId`, and the requested
`OrderStatus` transition, are business inputs rather than caller identity or
authority. Authorization uses the verified principal and stored order/menu
data, not those request values.

## Threat model: six answers

### 1. What is being built?

An ASP.NET Core API for AddisEats account authentication, restaurant/menu
browsing, menu maintenance, order placement/status changes, and an Admin-only
diagnostic/API-key branch.

### 2. What assets need protection?

JWT signing material, Admin API-key material, passwords and refresh-token
state, customer profiles and delivery addresses, order ownership/status,
restaurant verification/ownership claims, and server-maintained menu prices
and order totals.

### 3. Who are the relevant actors?

Anonymous internet clients, authenticated customers, restaurant operators,
couriers, Admin operators, automated credential-stuffing or resource-exhaustion
clients, and any reverse proxy or host that terminates TLS or supplies
forwarded headers.

### 4. Where are the trust boundaries and attack surfaces?

The public HTTP(S) boundary includes registration/login/refresh, query
parameters, JSON request bodies, menu/order routes, and the Admin header.
JWT validation separates authenticated callers from anonymous clients.
Resource authorization separates each customer/restaurant's orders. Runtime
configuration/User Secrets and the deployment TLS proxy are trusted
operational boundaries. Development Swagger is a separate, Development-only
surface.

### 5. What can go wrong?

Credential guessing or token replay; forged/expired tokens; IDOR across
customers or restaurants; mass assignment of owner, role, menu price, menu ID,
or order total; oversized bodies, arrays, pages, or query collections; order
and menu memory exhaustion; abusive authentication/ordering traffic; a
misconfigured permissive CORS origin; clickjacking/content-type/referrer
leakage; missing transport security; and leakage or reuse of signing/API keys.

### 6. What mitigations and residual risks remain?

Passwords use `PasswordHasher<User>`, access JWT validation checks issuer,
audience, signing key, and lifetime, refresh tokens rotate and are stored as
hashes, and order access uses resource handlers. Server-owned prices, IDs,
owners, and roles are not body-bound. Request/page/collection caps,
configuration-only CORS, HSTS, response security headers, rate limits, and
`Retry-After` address the identified abuse paths. Local checks verified
unauthorized/forbidden outcomes, header behavior, the body cap, and rate
limits.

Stores are in-memory and reset on process restart; rate limits are per-process
and keyed by the direct connection IP. When deployed behind a proxy, configure
only trusted forwarded-header proxies before relying on client IP partitioning.
Do not trust arbitrary `X-Forwarded-For` values. Admin identity provisioning
is out of band, and the Admin API key is an additional control rather than a
replacement for authorization. HSTS requires HTTPS at the application or
trusted TLS-terminating edge. Swagger's Development-only CSP permits inline
scripts/styles for the bundled UI; it is not enabled as a production endpoint.

## Runtime configuration

Set independent random values through User Secrets or the deployment secret
store; never copy real values into source control:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "<private-random-key-of-at-least-32-bytes>"
dotnet user-secrets set "Admin:ApiKey" "<different-private-random-key-of-at-least-32-bytes>"
```

Set `Cors:AllowedOrigins:0` to the exact production frontend origin. Add
additional explicit origins with subsequent numeric indexes only when needed.
