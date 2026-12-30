# Addis Eats API

## Day 53–70 Capstone

This ASP.NET Core Web API is a learning implementation for the Addis Eats backend.

## Architecture

Controllers, scoped interfaces/services, singleton in-memory state, middleware, JWT authentication, resource authorization, SignalR, local file storage, queued email output, fake AI classification, and health checks.

See the [API data contract](docs/api-standard.md) for canonical data formats, order validation, and examples.

See the [relational schema design](docs/schema-design.md) for the ER diagram, normalized relations, keys, and delete rules.

## Route Table

| Method | Path | Purpose | Success | Failure |
|---|---|---|---:|---|
| GET | /api/v1/menu | Search menu | 200 | 400 |
| GET | /api/v1/menu/{id} | Get menu item | 200 | 404 |
| GET | /api/v1/restaurants | Search restaurants | 200 | 400 |
| GET | /api/v1/restaurants/{id} | Get restaurant | 200 | 404 |
| POST | /api/v1/orders | Place order | 201 | 400, 404, 409, 401 |
| GET | /api/v1/orders/{id} | Get owned order | 200 | 401, 403, 404 |
| POST | /api/v1/auth/register | Register customer | 201 | 409 |
| POST | /api/v1/auth/login | Login | 200 | 401 |
| POST | /api/v1/auth/refresh | Refresh access token | 200 | 401 |
| POST | /api/v1/orders/{id}/complaints | Store complaint | 201 | 403, 404 |
| POST | /api/v1/menu-items/{id}/photo | Upload menu photo | 201 | 400, 401, 404 |

## Error Catalogue

| Code | Status | Message |
|---|---:|---|
| MENU_ITEM_NOT_FOUND | 404 | Menu item was not found. |
| RESTAURANT_NOT_FOUND | 404 | Restaurant was not found. |
| RESTAURANT_CLOSED | 409 | Restaurant is currently closed. |
| AMOUNT_INVALID | 400 | Amount is invalid. |
| ORDER_NOT_FOUND | 404 | Order was not found. |
| INVALID_CREDENTIALS | 401 | Mobile or password is invalid. |
| INVALID_REFRESH_TOKEN | 401 | Refresh token is invalid or expired. |
| INTERNAL_SERVER_ERROR | 500 | An unexpected error occurred. |

## Permission Matrix

| Capability | Customer | Restaurant | Courier |
|---|---|---|---|
| Read menu/restaurants | Yes | Yes | Yes |
| Place order | Yes | No | No |
| Read own order | Yes | Limited | Limited |
| Manage menu photo | No | Yes | No |
| Confirm delivery | No | No | Yes |

## Seed Accounts

- Customer: `0910000001` / `Customer123!`
- Restaurant: `0910000002` / `Restaurant123!`
- Courier: `0910000003` / `Courier123!`

## Security

The signing key comes from `Jwt:SigningKey` in user secrets or environment variables. No signing secret is stored in appsettings.json.

## Health and Failure Degradation

- `/health/live`: process liveness
- `/health/ready`: application readiness

| Dependency | Normal behaviour | Failure behaviour | API impact | Recovery |
|---|---|---|---|---|
| Email | .eml written to outbox | Worker logs failure | Order API remains successful | Retry/restart worker |
| AI | Fake classification enabled | Classification unavailable | Complaint remains stored | Enable valid provider |
| File storage | Files written outside project | Upload fails | 400/500 | Restore storage permissions |
| Database/state | In-memory state | Process restart loses data | All data resets | Use durable database |
| Job queue | In-memory bounded queue | Queue loses jobs on restart | Notifications delayed/lost | Durable broker |
| SignalR | Live status updates | Updates unavailable | REST still works | Reconnect |

## Known Limitations

- State is in memory; no durable relational database is configured.
- The AI implementation uses a fake client.
- Email delivery writes `.eml` files locally.
- The in-memory queue is not durable.

## Commands

```powershell
dotnet restore
dotnet build
dotnet run --urls http://127.0.0.1:5055
```
