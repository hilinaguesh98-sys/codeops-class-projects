# AddisEats API authorization exercise

## Local setup

The API requires a JWT signing key of at least 32 bytes. Demo account passwords
are required only in Development; seed passwords must be at least 12
characters. Keep all values out of source control:

```powershell
dotnet user-secrets init
dotnet user-secrets set "Jwt:SigningKey" "<private-random-key-of-at-least-32-bytes>"
dotnet user-secrets set "DemoUsers:CustomerOnePassword" "<private-password-of-at-least-12-characters>"
dotnet user-secrets set "DemoUsers:CustomerTwoPassword" "<private-password-of-at-least-12-characters>"
dotnet user-secrets set "DemoUsers:RestaurantPassword" "<private-password-of-at-least-12-characters>"
dotnet user-secrets set "DemoUsers:CourierPassword" "<private-password-of-at-least-12-characters>"
```

In Development the in-memory store seeds these accounts:

| Account | Mobile number | Role | Restaurant claim |
| --- | --- | --- | --- |
| Customer one | `+251911000001` | Customer | — |
| Customer two | `+251911000002` | Customer | — |
| Demo restaurant | `+251911000003` | Restaurant | `restaurant_id=42`, `restaurant_verified=true` |
| Demo courier | `+251911000004` | Courier | — |

Passwords are hashed with `PasswordHasher<User>`. They are never committed,
returned, or logged. Public registration creates Customer accounts only.
User, order, and menu data are in memory and reset on process restart.

## Permission matrix

`FallbackPolicy` requires an authenticated user. All controllers carry
`[Authorize]`; registration and login, plus the two genuine restaurant/menu
browse actions, explicitly opt out with `[AllowAnonymous]` on their actions.
`—` means the status does not apply to that endpoint.

| Method and endpoint | Access rule | Success | 400 | 401 | 403 | 404 | 409 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `POST /api/v1/auth/register` | Anonymous | 201 | 400 | — | — | — | 409 duplicate mobile |
| `POST /api/v1/auth/login` | Anonymous | 200 | 400 | 401 invalid credentials | — | — | — |
| `GET /api/v1/restaurants` | Anonymous browse | 200 | — | — | — | — | — |
| `GET /api/v1/restaurants/{restaurantId}/menu` | Anonymous browse | 200 | — | — | — | 404 unknown restaurant | — |
| `GET /api/v1/orders` | Authenticated | 200 | — | 401 | — | — | — |
| `GET /api/v1/orders/{id}` | Authenticated and order owner OR owning restaurant | 200 | — | 401 | 403 other user's/unrelated order | 404 unknown order | — |
| `POST /api/v1/orders` | Customer role | 201 | 400 | 401 | 403 non-customer role | — | — |
| `POST /api/v1/menus` | Restaurant role | 201 | 400 | 401 | 403 non-restaurant role | — | — |
| `POST /api/v1/menus/verified` | `VerifiedRestaurant` policy | 201 | 400 | 401 | 403 missing role or verification claim | — | — |
| `GET /WeatherForecast` | Authenticated (fallback policy) | 200 | — | 401 | — | — | — |

When the fallback policy was enabled, `GET /WeatherForecast` began returning
401 without a bearer token. That is intended: it is not a public browse route.
The authentication endpoints remain public because their actions override the
controller's `[Authorize]` with `[AllowAnonymous]`; restaurant and menu
browsing remain public for the same action-level reason. No browse/auth
endpoint unexpectedly returned 401.

Order reads are authorized against the order resource using
`IAuthorizationService`. `OrderOwnerHandler` succeeds when `sub` matches the
order's customer ID; `RestaurantOrderHandler` succeeds when
`restaurant_id` matches the order's restaurant ID. Both handle the same
requirement, so either rule grants access without weakening the other.

Menu creation requires `[Authorize(Roles = "Restaurant")]`; a courier token
receives 403, not 401. The separate `VerifiedRestaurant` policy requires both
the Restaurant role and `restaurant_verified=true`.

The policy cannot be expressed as `[Authorize(Roles = ...)]` because a roles
attribute can check role membership, but cannot also require a claim value.

## Authorization verification record

With valid tokens for both seeded customers, each customer's own order returned
200 and the other customer's order returned 403 in both directions. The seeded
restaurant received 200 for orders placed with restaurant 42, while the
courier remained forbidden from reading unrelated orders. The restaurant token
created a menu item with 201; the courier received 403 from both menu creation
routes. Requests without a token to the protected order, menu-create, and
weather endpoints returned 401. Swagger lists 401 and 403 for the affected
protected operations.
