# AddisEats API Design

## Design rules

- Paths use lowercase, plural, hyphenated nouns; `/menu-items` is plural and the hyphenated form is used instead of `menu`.
- `{id:int}` segments are identifiers. `area`, `areas`, `maxFeeEtb`, `page`, `limit`, `category`, and pagination parameters are filters and appear in the query string.
- Nesting stops at two levels: collection -> identifier -> child collection.
- There are no named action verbs in paths. Standard HTTP verbs express operations:
  - `GET` retrieves or searches.
  - `POST` creates a member of a collection.
  - `PATCH` partially updates an existing resource.
- `200 OK` returns an existing or updated representation. `201 Created` returns a newly created representation plus `Location`. `204 No Content` confirms a successful update that intentionally has no response body.
- Bad input, malformed requests, missing resources, conflicts, authentication failures, and authorization failures use `4xx`. `5xx` is reserved for unexpected server failures; bad input never produces `500`.
- Every error response uses RFC 7807 `ProblemDetails` with `type`, `title`, `status`, `detail`, `instance`, and an application `code` extension.
- Unknown query parameters are rejected consistently with `400 UNKNOWN_QUERY_PARAMETER`.
- `limit` accepts only `1` through `100`; values outside that range return `400 INVALID_LIMIT`.

## Logging policy

- `AddisEats.Api` logs at `Debug`; `Microsoft` and
  `Microsoft.EntityFrameworkCore` log at `Warning`. Every application log
  template includes the correlation ID as a structured field.
- `X-Correlation-Id` is accepted only when it is a GUID; otherwise the API
  generates a GUID. The same canonical ID is used in the response header and
  every application log line.
- Log only action name, HTTP method, response status, elapsed time, exception
  type, and correlation ID. Never log action arguments, request bodies, names,
  phone numbers, addresses, query values, raw paths, credentials, API keys,
  exception messages, or exception stacks.
- Console scopes are not emitted, avoiding framework-added request paths and
  identifiers from appearing in application log output.
- Use structured message templates with named placeholders. Do not interpolate
  or concatenate values into log messages.

## Complete route table

| Method | Path | Purpose | Success | Failure codes |
|---|---|---|---|---|
| POST | `/api/v1/auth/register` | Register a Customer account | `201` with safe user response and `Location` | `400 INVALID_MODEL`, `409 ACCOUNT_ALREADY_EXISTS` |
| POST | `/api/v1/auth/login` | Authenticate and issue access/refresh tokens | `200` with token pair | `400 INVALID_MODEL`, `401 INVALID_CREDENTIALS` |
| POST | `/api/v1/auth/refresh` | Rotate an opaque refresh token | `200` with a new token pair | `400 INVALID_MODEL`, `401 INVALID_REFRESH_TOKEN` |
| POST | `/api/v1/auth/logout` | Revoke the caller's refresh token | `204` | `400 INVALID_MODEL`, `401 UNAUTHENTICATED`, `401 INVALID_REFRESH_TOKEN` |
| GET | `/api/v1/users/{id:guid}` | Retrieve the caller's account details | `200` with `UserResponse` | `401 UNAUTHENTICATED`, `403 FORBIDDEN`, `404 USER_NOT_FOUND` |
| GET | `/api/v1/restaurants` | Search restaurants using query filters | `200` with restaurant array | `400 INVALID_PAGE`, `400 INVALID_LIMIT`, `400 UNKNOWN_QUERY_PARAMETER`, `400 INVALID_MODEL` |
| GET | `/api/v1/restaurants/{id:int}` | Retrieve one restaurant | `200` with `RestaurantDto` | `400 UNKNOWN_QUERY_PARAMETER`, `404 RESTAURANT_NOT_FOUND` |
| GET | `/api/v1/restaurants/{id:int}/menu-items` | Retrieve menu items for one restaurant | `200` with menu-item array | `400 UNKNOWN_QUERY_PARAMETER`, `404 RESTAURANT_NOT_FOUND` |
| GET | `/api/v1/menu-items` | Search menu items by category/page | `200` with menu-item array | `400 INVALID_PAGE`, `400 UNKNOWN_QUERY_PARAMETER`, `400 INVALID_MODEL` |
| GET | `/api/v1/menu-items/{id:int}` | Retrieve one menu item | `200` with `MenuItem` | `400 UNKNOWN_QUERY_PARAMETER`, `404 MENU_ITEM_NOT_FOUND` |
| POST | `/api/v1/menu-items` | Create a menu item | `201` with menu item and `Location` | `400 INVALID_PRICE`, `400 INVALID_MODEL`, `401 UNAUTHENTICATED`, `409 MENU_ITEM_CONFLICT`, `400 UNKNOWN_QUERY_PARAMETER`, `415 UNSUPPORTED_MEDIA_TYPE` |
| GET | `/api/v1/orders/{id:int}` | Retrieve one order | `200` with `OrderDto` | `401 UNAUTHENTICATED`, `400 UNKNOWN_QUERY_PARAMETER`, `404 ORDER_NOT_FOUND` |
| POST | `/api/v1/orders` | Create an order | `201` with `OrderDto` and `Location` | `401 UNAUTHENTICATED`, `400 INVALID_TOTAL`, `400 INVALID_MODEL`, `400 UNKNOWN_QUERY_PARAMETER`, `415 UNSUPPORTED_MEDIA_TYPE` |
| PATCH | `/api/v1/orders/{id:int}` | Partially update order status | `204` with no body | `401 UNAUTHENTICATED`, `400 INVALID_MODEL`, `400 UNKNOWN_QUERY_PARAMETER`, `404 ORDER_NOT_FOUND`, `409 ORDER_ALREADY_COMPLETED`, `415 UNSUPPORTED_MEDIA_TYPE` |
| POST | `/api/v1/failures/exception` | Verify global exception handling | `500` safe problem response | `401 UNAUTHENTICATED`, `500 INTERNAL_SERVER_ERROR` |
| GET | `/admin` | Admin branch, protected by bearer token and API key | `200` | `401 UNAUTHENTICATED` |

## Authentication and token lifecycle

The `User` entity stores an ID, display name, Ethiopian mobile number, role,
and an ASP.NET Core `PasswordHasher<User>` password hash. Registration only
creates Customer accounts and returns a safe `UserResponse`; neither the
password nor its hash is returned. Login issues a 15-minute signed JWT with
`sub`, `jti`, `name`, and `role` claims and a fourteen-day opaque refresh
token.

Refresh tokens are random, URL-safe values. The in-memory refresh-token store
keeps only each token's SHA-256 hash, user ID, expiry, revocation timestamp,
and `ReplacedBy` hash. Refresh rotates the pair and revokes the old token.
Reusing a revoked token returns `401 INVALID_REFRESH_TOKEN` and revokes that
user's remaining active refresh tokens. Logout requires both a valid bearer
access token and an active refresh token belonging to the same user; it
revokes the refresh token. As JWTs are stateless, logout does not invalidate
an already-issued access token before its expiry.

JWT validation requires a valid signing key, issuer, audience, and lifetime;
clock skew is 30 seconds. Authentication middleware runs before authorization.
The authentication endpoints `register`, `login`, and `refresh` are public;
logout, user details, order operations, menu creation, diagnostics, and the
admin branch require a valid access token. Restaurant and menu browse GETs
remain public.

Configure the signing key through .NET User Secrets (the application reads it
from the `Jwt:SigningKey` configuration key):

```powershell
dotnet user-secrets set "Jwt:SigningKey" "<private-random-key-of-at-least-32-bytes>"
```

The current `Jwt:SigningKey` User Secrets configuration is temporary for this
exercise until Day 63. Never commit the signing key to `appsettings.json` or
source control.

## Error catalogue

| Code | Status | Message |
|---|---|---|
| `INVALID_MODEL` | `400` | The request body or parameters are invalid. |
| `UNKNOWN_QUERY_PARAMETER` | `400` | Unknown query parameter(s): `<names>`. |
| `INVALID_PAGE` | `400` | Page must be greater than zero. |
| `INVALID_LIMIT` | `400` | Limit must be between 1 and 100. |
| `INVALID_PRICE` | `400` | Menu item price must be greater than zero. |
| `RESTAURANT_NOT_FOUND` | `404` | Restaurant `<id>` was not found. |
| `MENU_ITEM_NOT_FOUND` | `404` | Menu item `<id>` was not found. |
| `ORDER_NOT_FOUND` | `404` | Order `<id>` was not found. |
| `MENU_ITEM_CONFLICT` | `409` | A menu item with that ID already exists. |
| `ORDER_ALREADY_COMPLETED` | `409` | An already completed order cannot be cancelled. |
| `ACCOUNT_ALREADY_EXISTS` | `409` | An account with this mobile number already exists. |
| `INVALID_CREDENTIALS` | `401` | The mobile number or password is incorrect. |
| `INVALID_REFRESH_TOKEN` | `401` | The refresh token is expired, revoked, or invalid. |
| `UNAUTHENTICATED` | `401` | A valid bearer access token is required. |
| `FORBIDDEN` | `403` | The authenticated user cannot access this resource. |
| `USER_NOT_FOUND` | `404` | No account exists with this identifier. |

The development `/admin` branch additionally requires its existing API-key
header after bearer authentication.

## Day 8 validation design

Every request type uses data annotations with custom messages. Request types cover restaurant search, menu-item creation/search, order creation/status updates, and query values. `CreateOrderRequest` and `CreateMenuItemRequest` use `IValidatableObject` for cross-field rules.

`EthiopianMobileAttribute` accepts `09xxxxxxxx`, `07xxxxxxxx`, `+2519xxxxxxxx`, and `+2517xxxxxxxx`. `EtbAmountAttribute` rejects zero, negative values, and values with more than two decimal places.

No request type accepts a monetary order total. The order service resolves every `MenuItemId`, multiplies it by server-stored `Price` and requested quantity, and computes the order total. An order with a 95 ETB server total is rejected with `422 MINIMUM_ORDER_TOTAL`.

`Result<T>` represents failures from restaurant lookup/search, menu lookup/search/create, and order get/place/status operations. Catalogue codes must originate from real requests:

| Code | Status | Real trigger |
|---|---|---|
| `INVALID_MODEL` | `400` | Invalid/missing annotation fields |
| `UNKNOWN_QUERY_PARAMETER` | `400` | Unrecognized query key |
| `INVALID_PAGE` | `400` | `page=0` or negative |
| `INVALID_LIMIT` | `400` | `limit=0` or `limit>100` |
| `INVALID_PRICE` | `400` | Zero or negative menu price |
| `RESTAURANT_NOT_FOUND` | `404` | Unknown restaurant ID |
| `MENU_ITEM_NOT_FOUND` | `404` | Unknown menu item ID |
| `ORDER_NOT_FOUND` | `404` | Unknown order ID |
| `MENU_ITEM_CONFLICT` | `409` | Duplicate menu item ID |
| `ORDER_ALREADY_COMPLETED` | `409` | Cancelling a completed order |
| `MINIMUM_ORDER_TOTAL` | `422` | Server-computed total below 100 ETB |

`ExceptionMiddleware` is the first middleware. It logs only the exception type
and correlation ID, then returns `500 ProblemDetails` with
`INTERNAL_SERVER_ERROR` and `correlationId`. Exception messages and stack traces
are not written to logs or responses. `POST /api/v1/failures/exception`
verifies this beyond the order endpoint.

## Day 9 middleware pipeline

### Canonical pipeline

```text
ExceptionMiddleware
CorrelationIdMiddleware
RequestTimingMiddleware
Development Swagger
HttpsRedirection
Cors
// UseRateLimiter (future)
// UseAuthentication (future)
UseAuthorization
Map("/admin", ApiKeyMiddleware branch)
MapControllers
```

Line-by-line reason:

1. `ExceptionMiddleware` is first so exceptions from every later middleware and endpoint are converted to `500 ProblemDetails` with a trace ID and no stack trace.
2. `CorrelationIdMiddleware` follows exception handling so it can reject neither exceptions nor headers; it accepts `X-Correlation-Id` or generates an ID, sets `TraceIdentifier`, and returns the header on every response.
3. `RequestTimingMiddleware` follows correlation middleware so both the timing
   log and downstream responses share the correlation ID. It logs method,
   status, elapsed milliseconds, and correlation ID (never the raw path);
   elapsed time above `1000ms` is `Warning`, otherwise `Information`.
4. Swagger middleware is kept inside Development and comes after global diagnostics/correlation/timing.
5. HTTPS redirection comes after Swagger and before CORS/authorization.
6. CORS runs before authentication/authorization/routing endpoints so browser preflight and origin handling can complete.
7. `UseRateLimiter` is present as a comment in the canonical future position after CORS and before authentication.
8. `UseAuthentication` is present as a comment after rate limiting and before authorization.
9. `UseAuthorization` remains active after authentication's documented position. It runs after CORS and before endpoint branches.
10. `Map("/admin", ...)` is the API-key branch and is registered before `MapControllers`.
11. `MapControllers` is final and executes normal MVC endpoints.

### Correlation and timing verification

Sending `X-Correlation-Id: 00000000-0000-4000-8000-000000000123` returned:

```text
X-Correlation-Id: 00000000-0000-4000-8000-000000000123
```

The log scope and both request log entries carried the same ID:

```text
Executing action ...RestaurantsController.GetById (AddisEats.Api). CorrelationId=00000000-0000-4000-8000-000000000123
Request completed. CorrelationId=00000000-0000-4000-8000-000000000123 Method=GET Status=200 ElapsedMs=148
```

### Admin Map branch

`GET /admin` without `X-Admin-Key` short-circuits with `401 UNAUTHENTICATED` and never calls the branch endpoint.
`GET /admin` with `X-Admin-Key: admin-secret` passes through and returns `200`:

```json
{"branch":"admin","correlationId":"8e38a8dbe3e54ffebad9e9f4ac1f52fa"}
```

### Action filter

`AuditActionFilter` is an MVC action filter. It logs the action name and
correlation ID after model binding, but never serializes or logs
`ActionArguments`. Middleware cannot perform this action-specific logging
because MVC action selection has not yet occurred at most middleware boundaries.

No middleware constructor accepts a scoped service. Request timing and correlation constructors receive only singleton/convention dependencies (`RequestDelegate`, logger), keeping middleware lifetime and scope behavior safe.
