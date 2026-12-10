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
| POST | `/api/v1/auth/register` | Register a Customer account | `201` with safe user response and `Location` | `400 INVALID_MODEL`, `409 ACCOUNT_ALREADY_EXISTS`, `413 REQUEST_TOO_LARGE`, `429 RATE_LIMITED` |
| POST | `/api/v1/auth/login` | Authenticate and issue access/refresh tokens | `200` with token pair | `400 INVALID_MODEL`, `401 INVALID_CREDENTIALS`, `413 REQUEST_TOO_LARGE`, `429 RATE_LIMITED` |
| POST | `/api/v1/auth/refresh` | Rotate an opaque refresh token | `200` with a new token pair | `400 INVALID_MODEL`, `401 INVALID_REFRESH_TOKEN`, `413 REQUEST_TOO_LARGE`, `429 RATE_LIMITED` |
| POST | `/api/v1/auth/logout` | Revoke the caller's refresh token | `204` | `400 INVALID_MODEL`, `401 UNAUTHENTICATED`, `401 INVALID_REFRESH_TOKEN`, `403 FORBIDDEN`, `413 REQUEST_TOO_LARGE`, `429 RATE_LIMITED` |
| GET | `/api/v1/users/{id:guid}` | Retrieve the caller's account details | `200` with `UserResponse` | `401 UNAUTHENTICATED`, `403 FORBIDDEN`, `404 USER_NOT_FOUND` |
| GET | `/api/v1/restaurants` | Search restaurants using query filters | `200` with restaurant array | `400 INVALID_PAGE`, `400 INVALID_LIMIT`, `400 UNKNOWN_QUERY_PARAMETER`, `400 INVALID_MODEL` |
| GET | `/api/v1/restaurants/{id:int}` | Retrieve one restaurant | `200` with `RestaurantDto` | `400 UNKNOWN_QUERY_PARAMETER`, `404 RESTAURANT_NOT_FOUND` |
| GET | `/api/v1/restaurants/{id:int}/menu-items` | Retrieve menu items for one restaurant | `200` with menu-item array | `400 UNKNOWN_QUERY_PARAMETER`, `404 RESTAURANT_NOT_FOUND` |
| GET | `/api/v1/menu-items` | Search menu items by category/page | `200` with menu-item array | `400 INVALID_PAGE`, `400 UNKNOWN_QUERY_PARAMETER`, `400 INVALID_MODEL` |
| GET | `/api/v1/menu-items/{id:int}` | Retrieve one menu item | `200` with `MenuItem` | `400 UNKNOWN_QUERY_PARAMETER`, `404 MENU_ITEM_NOT_FOUND` |
| POST | `/api/v1/menu-items` | Create a menu item; server assigns its ID and configured price | `201` with menu item and `Location` | `400 INVALID_MODEL`, `401 UNAUTHENTICATED`, `403 FORBIDDEN`, `409 MENU_CAPACITY_REACHED`, `413 REQUEST_TOO_LARGE`, `415 UNSUPPORTED_MEDIA_TYPE` |
| GET | `/api/v1/orders/{id:int}` | Retrieve an owned order or an order for the caller's restaurant | `200` with `OrderDto` | `401 UNAUTHENTICATED`, `403 FORBIDDEN`, `400 UNKNOWN_QUERY_PARAMETER`, `404 ORDER_NOT_FOUND`, `429 RATE_LIMITED` |
| POST | `/api/v1/orders?restaurantId={id}` | Create an order owned by the caller; restaurant is a query resource selector | `201` with `OrderDto` and `Location` | `401 UNAUTHENTICATED`, `403 FORBIDDEN`, `400 INVALID_MODEL`, `400 UNKNOWN_QUERY_PARAMETER`, `404 RESTAURANT_NOT_FOUND` / `MENU_ITEM_NOT_FOUND`, `413 REQUEST_TOO_LARGE`, `415 UNSUPPORTED_MEDIA_TYPE`, `422 MINIMUM_ORDER_TOTAL`, `429 RATE_LIMITED`, `503 ORDER_CAPACITY_REACHED` |
| PATCH | `/api/v1/orders/{id:int}` | Update status for an order at the caller's restaurant | `204` with no body | `401 UNAUTHENTICATED`, `403 FORBIDDEN`, `400 INVALID_MODEL`, `400 UNKNOWN_QUERY_PARAMETER`, `404 ORDER_NOT_FOUND`, `409 ORDER_ALREADY_COMPLETED`, `413 REQUEST_TOO_LARGE`, `415 UNSUPPORTED_MEDIA_TYPE`, `429 RATE_LIMITED` |
| POST | `/api/v1/failures/exception` | Verify global exception handling | `500` safe problem response | `401 UNAUTHENTICATED`, `403 FORBIDDEN`, `500 INTERNAL_SERVER_ERROR` |
| GET | `/admin` | Admin branch, protected by Admin role and API key | `200` | `401 UNAUTHENTICATED` (missing/invalid bearer token or API key), `403 FORBIDDEN` |

## Permission matrix

The matrix covers every application route. `401` means no valid access token;
`403` means the caller is authenticated but lacks the required role, claim, or
resource relationship. Public routes are explicitly marked `Public` for every
role so no cell is implicit.

| Method and route | Anonymous | Customer | Restaurant | Courier | Admin |
|---|---|---|---|---|---|
| `POST /api/v1/auth/register` | Public | Public | Public | Public | Public |
| `POST /api/v1/auth/login` | Public | Public | Public | Public | Public |
| `POST /api/v1/auth/refresh` | Public | Public | Public | Public | Public |
| `POST /api/v1/auth/logout` | `401` | Own active refresh token | Own active refresh token | Own active refresh token | Own active refresh token |
| `GET /api/v1/users/{id}` | `401` | Own profile only | Own profile only | Own profile only | Own profile only |
| `GET /api/v1/restaurants` | Public | Public | Public | Public | Public |
| `GET /api/v1/restaurants/{id}` | Public | Public | Public | Public | Public |
| `GET /api/v1/restaurants/{id}/menu-items` | Public | Public | Public | Public | Public |
| `GET /api/v1/menu-items` | Public | Public | Public | Public | Public |
| `GET /api/v1/menu-items/{id}` | Public | Public | Public | Public | Public |
| `POST /api/v1/menu-items` | `401` | `403` | Verified restaurant only | `403` | `403` |
| `GET /api/v1/orders/{id}` | `401` | Own only | Own restaurant | `403` | `403` |
| `POST /api/v1/orders` | `401` | Create own only | `403` | `403` | `403` |
| `PATCH /api/v1/orders/{id}` | `401` | `403` | Own restaurant only | `403` | `403` |
| `POST /api/v1/failures/exception` | `401` | `403` | `403` | `403` | Allowed |
| `GET /admin` | `401` | `403` | `403` | `403` | Admin role and valid API key |
| Development Swagger UI and JSON | Public | Public | Public | Public | Public |

Controllers default to `[Authorize]`; the restaurant browse actions and
authentication registration, login, and refresh actions use explicit
`[AllowAnonymous]`. The fallback policy also requires an authenticated user
for routed endpoints without their own authorization metadata.

`VerifiedRestaurant` requires both the `Restaurant` role and the
`restaurant_verified=true` claim. The claim is emitted only for a restaurant
identity provisioned with a restaurant ID and verified status; public
registration cannot assign roles, restaurant IDs, or verification.

Order resource authorization is enforced on every order operation.
`OrderOwnerHandler` allows a customer to read their own order and authorizes
creation only when the prospective owner's ID is the authenticated customer.
`OrderRestaurantHandler` allows a restaurant to read or update orders only
when the order's restaurant ID matches its signed `restaurant_id` claim.
These independent handlers satisfy the same read requirement as alternatives,
so either legitimate relationship grants read access without weakening the
other. Create-order ownership is assigned from `sub`, never from request data.
Permission failures return `Forbid()` (403), not `Unauthorized()` (401).

The Admin role is provisioned out of band; there is no public role-assignment
route. The development Swagger middleware is public only in Development.

## Authentication and token lifecycle

The `User` entity stores an ID, display name, notification email address,
Ethiopian mobile number, role, and an ASP.NET Core `PasswordHasher<User>`
password hash. Registration only
creates Customer accounts and returns a safe `UserResponse`; neither the
password nor its hash is returned. Login issues a 15-minute signed JWT with
`sub`, `jti`, `name`, and `role` claims and a fourteen-day opaque refresh
token.

Refresh tokens are random, URL-safe values. The in-memory refresh-token store
keeps only each token's SHA-256 hash, user ID, expiry, revocation timestamp,
and `ReplacedBy` hash. Refresh rotates the pair and revokes the old token.
Reusing a revoked token returns `401 INVALID_REFRESH_TOKEN` and revokes that
user's remaining active refresh tokens. Logout requires a valid bearer access
token and an active refresh token. It returns `403 FORBIDDEN` if that refresh
token belongs to another user and revokes it only when it belongs to the
caller. As JWTs are stateless, logout does not invalidate an already-issued
access token before its expiry.

JWT validation requires a valid signing key, issuer, audience, and lifetime;
clock skew is 30 seconds. Authentication middleware runs before authorization.
The authentication endpoints `register`, `login`, and `refresh` are public;
logout, user details, order operations, menu creation, diagnostics, and the
admin branch require a valid access token. Restaurant and menu browse GETs
remain public. See the permission matrix for role and resource-level rules.

Configure the signing key through .NET User Secrets (the application reads it
from the `Jwt:SigningKey` configuration key). Configure the independent Admin
API key the same way; neither secret has an application-settings default:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "<private-random-key-of-at-least-32-bytes>"
dotnet user-secrets set "Admin:ApiKey" "<different-private-random-key-of-at-least-32-bytes>"
```

The current `Jwt:SigningKey` User Secrets configuration is temporary for this
exercise until Day 63. Never commit the signing key to `appsettings.json` or
source control. CORS reads the explicit origin list from
`Cors:AllowedOrigins`; set `Cors:AllowedOrigins:0` in the deployment
configuration for the production frontend origin.

See [SECURITY.md](./SECURITY.md) for the complete checklist, threat model,
controls, validation evidence, and residual risks.

## Error catalogue

| Code | Status | Message |
|---|---|---|
| `INVALID_MODEL` | `400` | The request body or parameters are invalid. |
| `REQUEST_TOO_LARGE` | `413` | The request body exceeds 65536 bytes. |
| `UNKNOWN_QUERY_PARAMETER` | `400` | Unknown query parameter(s): `<names>`. |
| `INVALID_PAGE` | `400` | Page must be between 1 and 10000. |
| `INVALID_LIMIT` | `400` | Limit must be between 1 and 100. |
| `INVALID_AREA_FILTERS` | `400` | At most 10 area filters with 50 characters each may be supplied. |
| `RESTAURANT_NOT_FOUND` | `404` | Restaurant `<id>` was not found. |
| `MENU_ITEM_NOT_FOUND` | `404` | Menu item `<id>` was not found. |
| `ORDER_NOT_FOUND` | `404` | Order `<id>` was not found. |
| `MENU_CAPACITY_REACHED` | `409` | The menu catalogue has reached its 100-item cap. |
| `ORDER_ALREADY_COMPLETED` | `409` | An already completed order cannot be cancelled. |
| `RATE_LIMITED` | `429` | Wait for the `Retry-After` interval before retrying. |
| `ORDER_CAPACITY_REACHED` | `503` | The in-memory order store has reached its 10000-order cap. |
| `ACCOUNT_ALREADY_EXISTS` | `409` | An account with this mobile number already exists. |
| `INVALID_CREDENTIALS` | `401` | The mobile number or password is incorrect. |
| `INVALID_REFRESH_TOKEN` | `401` | The refresh token is expired, revoked, or invalid. |
| `UNAUTHENTICATED` | `401` | A valid bearer access token is required. |
| `FORBIDDEN` | `403` | The authenticated user cannot access this resource. |
| `USER_NOT_FOUND` | `404` | No account exists with this identifier. |

The development `/admin` branch additionally requires the Admin role and its
configured `X-Admin-Key` header after bearer authentication. The previous
hard-coded demo key was removed.

## Day 8 validation design

Request types use data annotations with custom messages. Restaurant searches
accept at most 10 area filters, page numbers are capped at 10000, and page
limits are capped at 100. Orders accept at most 20 distinct menu items and 20
total units. Menu collections and the in-memory order store are bounded.
`CreateMenuItemRequest` contains only a name and category; the server assigns
the menu ID and configured price. `CreateOrderRequest` contains only the
delivery address and menu quantities. The authenticated subject supplies the
customer owner, and `restaurantId` is a query resource selector rather than a
body-bound permission field. Menu prices and order totals are calculated or
configured server-side.

`EthiopianMobileAttribute` accepts `09xxxxxxxx`, `07xxxxxxxx`, `+2519xxxxxxxx`, and `+2517xxxxxxxx`. `EtbAmountAttribute` rejects zero, negative values, and values with more than two decimal places on query filters.

No request type accepts a menu price or order total. The order service resolves
every `MenuItemId`, multiplies it by server-stored `Price` and requested
quantity, and computes the order total. An order with a 95 ETB server total is
rejected with `422 MINIMUM_ORDER_TOTAL`.

`Result<T>` represents failures from restaurant lookup/search, menu lookup/search/create, and order get/place/status operations. Catalogue codes must originate from real requests:

| Code | Status | Real trigger |
|---|---|---|
| `INVALID_MODEL` | `400` | Invalid/missing annotation fields |
| `UNKNOWN_QUERY_PARAMETER` | `400` | Unrecognized query key |
| `INVALID_PAGE` | `400` | `page` is outside 1 through 10000 |
| `INVALID_LIMIT` | `400` | `limit=0` or `limit>100` |
| `INVALID_AREA_FILTERS` | `400` | Too many or overlong area filters |
| `RESTAURANT_NOT_FOUND` | `404` | Unknown restaurant ID |
| `MENU_ITEM_NOT_FOUND` | `404` | Unknown menu item ID |
| `ORDER_NOT_FOUND` | `404` | Unknown order ID |
| `MENU_CAPACITY_REACHED` | `409` | The menu catalogue reached 100 items |
| `ORDER_ALREADY_COMPLETED` | `409` | Cancelling a completed order |
| `RATE_LIMITED` | `429` | The auth or ordering rate limit was exceeded |
| `ORDER_CAPACITY_REACHED` | `503` | The in-memory order store reached 10000 orders |
| `MINIMUM_ORDER_TOTAL` | `422` | Server-computed total below 100 ETB |

`SecurityHeadersMiddleware` wraps the pipeline so headers are present on
failures as well. `ExceptionMiddleware` logs only the exception type and
correlation ID, then returns `500 ProblemDetails` with
`INTERNAL_SERVER_ERROR` and `correlationId`. Exception messages and stack traces
are not written to logs or responses. `POST /api/v1/failures/exception`
verifies this beyond the order endpoint.

## Day 9 middleware pipeline

### Canonical pipeline

```text
SecurityHeadersMiddleware
ExceptionMiddleware
CorrelationIdMiddleware
RequestTimingMiddleware
Development Swagger
Hsts (outside Development)
HttpsRedirection
Routing
Cors
RateLimiter
UseAuthentication
UseAuthorization
Map("/admin", Admin role + ApiKeyMiddleware branch)
MapControllers
```

Line-by-line reason:

1. `SecurityHeadersMiddleware` registers response headers before later middleware, including on errors and redirects, removes `Server`, and applies a Swagger-specific CSP only to the Development docs UI.
2. `ExceptionMiddleware` converts exceptions from every later middleware and endpoint to `500 ProblemDetails` with a trace ID and no stack trace.
3. `CorrelationIdMiddleware` follows exception handling so it can accept `X-Correlation-Id` or generate an ID, set `TraceIdentifier`, and return the header on every response.
4. `RequestTimingMiddleware` follows correlation middleware so both the timing
   log and downstream responses share the correlation ID. It logs method,
   status, elapsed milliseconds, and correlation ID (never the raw path);
   elapsed time above `1000ms` is `Warning`, otherwise `Information`.
5. Swagger middleware is enabled only in Development and comes after global diagnostic middleware.
6. HSTS is enabled outside Development and precedes HTTPS redirection.
7. HTTPS redirection runs before routing.
8. Routing selects endpoint metadata before CORS and rate-limit policy selection.
9. CORS uses only the explicit origins in `Cors:AllowedOrigins`.
10. Rate limiting runs before authentication/authorization and sets `Retry-After` on rejected auth and order requests.
11. `UseAuthentication` establishes the caller before any authorization decisions.
12. `UseAuthorization` applies endpoint attributes and the authenticated-user fallback policy after authentication.
13. `Map("/admin", ...)` requires an authenticated Admin role and configured API key before returning the branch response.
14. `MapControllers` executes MVC routes with role and resource authorization.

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

`GET /admin` without a valid bearer token returns `401 UNAUTHENTICATED`.
A non-Admin bearer token returns `403 FORBIDDEN`, even when the API key is
present. An Admin bearer token with a configured `X-Admin-Key` returns `200`:

```json
{"branch":"admin","correlationId":"8e38a8dbe3e54ffebad9e9f4ac1f52fa"}
```

### Action filter

`AuditActionFilter` is an MVC action filter. It logs the action name and
correlation ID after model binding, but never serializes or logs
`ActionArguments`. Middleware cannot perform this action-specific logging
because MVC action selection has not yet occurred at most middleware boundaries.

No middleware constructor accepts a scoped service. Request timing and correlation constructors receive only singleton/convention dependencies (`RequestDelegate`, logger), keeping middleware lifetime and scope behavior safe.

## Order notification matrix

The API currently raises one domain event. Every event/channel cell is listed;
SMS content is prepared for this event but no SMS provider is configured.

| Event | Trigger | Email | SMS |
|---|---|---|---|
| `OrderPlaced` | An order passes validation and is stored. | Send the `Order confirmed` HTML and plain-text alternatives to the customer's registered email. Retry timeouts up to three attempts with exponential backoff; use the same order-based idempotency key on every attempt. | Not dispatched. The prepared message and character count are shown below. |

`OrderService` only publishes `OrderPlaced`; `OrderPlacedNotificationHandler`
resolves the customer and renders the email outside the order service. The
`EmailMessage` constructor requires both the HTML and plain-text bodies.
`FileEmailSender` writes MIME `.eml` files under the ignored `outbox/` folder;
the idempotency key determines the filename, so a retry after a lost
acknowledgement does not create another message.

The order-confirmed templates are
[OrderConfirmed.html](./Templates/OrderConfirmed.html) and
[OrderConfirmed.txt](./Templates/OrderConfirmed.txt). The HTML renderer encodes
the customer name before substitution. The seeded test customer
`<script>alert('x')</script>` is rendered as
`&lt;script&gt;alert(&#x27;x&#x27;)&lt;/script&gt;`, not executable markup.
The same generated message shows the total as `ETB 245.50` and converts its
UTC `PlacedOnUtc` timestamp to Addis Ababa time (`EAT`, UTC+03:00). The
generated `.eml` was inspected in `outbox/`.

SMS body (78 characters):

```text
Hi Abebe, your AddisEats order #42 is confirmed. Total: ETB 245.00. Thank you!
```

የአማርኛ ፊደላት በUCS-2 ስለሚቆጠሩ፣ አንድ SMS 70 ቁምፊዎችን እና ተከታታይ የተከፋፈለ እያንዳንዱ SMS 67 ቁምፊዎችን ይይዛል።
