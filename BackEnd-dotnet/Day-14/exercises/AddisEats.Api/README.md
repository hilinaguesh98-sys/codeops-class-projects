# AddisEats API authorization and upload exercise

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

## Photo storage and upload behavior

`IFileStorage` is implemented by `LocalFileStorage` and registered as scoped.
By default, files are saved under repository-level `local-data/AddisEats`,
outside the API project folder. `/local-data/` is listed in the repository
root `.gitignore`. `Storage:RootPath` can override the default root for local
testing or deployment.

Menu photos use `POST /api/v1/menu-items/{id}/photo`. The caller must have the
Restaurant role and its `restaurant_id` claim must own the menu item. The
request is capped at five MiB; only `.jpg`, `.jpeg`, and `.png` are accepted,
their declared MIME type must match the extension, and the file signature is
checked. Each validation failure has its own catalogue code:

| Failure | Status | Catalogue code |
| --- | ---: | --- |
| Missing file | 400 | `PHOTO_FILE_REQUIRED` |
| Empty file | 400 | `PHOTO_FILE_EMPTY` |
| Request exceeds the five-MiB request limit | 413 | `PHOTO_REQUEST_TOO_LARGE` |
| File exceeds the five-MiB file limit | 413 | `PHOTO_FILE_TOO_LARGE` |
| Extension is not allowed | 400 | `PHOTO_EXTENSION_NOT_ALLOWED` |
| Declared content type does not match extension | 400 | `PHOTO_CONTENT_TYPE_MISMATCH` |
| Image signature does not match | 400 | `PHOTO_SIGNATURE_INVALID` |
| Menu item does not exist | 404 | `MENU_ITEM_NOT_FOUND` |
| Restaurant does not own the menu item | 403 | `MENU_PHOTO_NOT_OWNED` |

Stored files receive random GUID names with the validated image extension.
The original filename is kept separately in photo metadata and is never used
as a disk path. A successful upload returns 201 and a `Location` pointing to
`GET /api/v1/menu-items/{id}/photo`. That read endpoint is public and sets
`Cache-Control: public, max-age=3600`. Replacing a photo removes the previous
file after the new upload is saved.

Courier confirmations use
`POST` and `GET /api/v1/orders/{orderId}/courier-confirmation`; both require
the Courier role and set `Cache-Control: private, no-store`. The confirmation
file is stored separately from public menu photos.

### Upload verification record

- A text file renamed to `.jpg`, declared as `image/jpeg`, returned
  `400 PHOTO_SIGNATURE_INVALID`.
- Unsupported extension, mismatched declared content type, empty file, and
  request over five MiB returned their distinct catalogue codes listed above.
- A real generated JPEG returned 201, and the Location header pointed to its
  read endpoint. Reading it returned 200 with a public cache directive, and
  the stored JPEG decoded successfully.
- I temporarily omitted the stream rewind after checking the image signature.
  The 631-byte JPEG then stored as 623 bytes, beginning
  `49-46-00-01-01-01-00-60` instead of `FF-D8-FF`; opening it with the image
  decoder failed. Restoring `content.Position = 0` before storage preserved
  the complete image.
- Uploading the same menu photo three times produced three different GUID
  filenames, while only one file remained in the menu-photo directory.
- A courier confirmation upload returned 201; its read returned 200 with both
  `private` and `no-store` cache directives.
