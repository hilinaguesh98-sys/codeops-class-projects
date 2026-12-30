# Addis Eats relational schema design

## Scope and conventions

This is the PostgreSQL design for the Addis Eats API's accounts, restaurants,
menus, orders, order status, complaints, courier assignments, and refresh
sessions. Payment and promotion relations are out of scope because this API
does not currently accept or expose payment or promotion records.

The schema follows the [API data contract](api-standard.md):

- API-visible numeric identifiers are positive 32-bit integers. Opaque
  `customer_id` values remain case-sensitive strings (1–128 characters).
- Every stored monetary value is an integer number of santim. The API emits
  `ETB` as the currency; because ETB is the only supported currency, no
  repeated currency column is stored.
- Instants use PostgreSQL `timestamptz`; the API serializes them in UTC with a
  `Z` suffix.
- Phone numbers use E.164 Ethiopian mobile form: `+251` followed by `9` or
  `7` and eight digits.
- Order statuses use the contract values `placed`, `preparing`,
  `outForDelivery`, `delivered`, and `cancelled`.

`PK` marks a primary key, `FK` a foreign key, and `AK` an alternate candidate
key enforced with `UNIQUE`. Every generated integer primary key also has
`CHECK (id > 0)`. Foreign-key columns are `NOT NULL` unless explicitly marked
nullable.

## ER diagram

```mermaid
erDiagram
    USER_ACCOUNTS ||--o| CUSTOMER_PROFILES : authenticates
    USER_ACCOUNTS ||--o| RESTAURANTS : owns
    USER_ACCOUNTS ||--o| COURIERS : authenticates
    USER_ACCOUNTS ||--o{ REFRESH_SESSIONS : has
    USER_ACCOUNTS o|--o{ ORDER_STATUS_EVENTS : records
    CUSTOMER_PROFILES ||--o{ ORDERS : places
    RESTAURANTS ||--o{ MENU_ITEMS : offers
    RESTAURANTS ||--o{ ORDERS : receives
    ORDERS ||--|{ ORDER_ITEMS : contains
    MENU_ITEMS ||--o{ ORDER_ITEMS : selected_as
    ORDERS ||--o| COMPLAINTS : may_have
    ORDERS ||--o{ COURIER_ASSIGNMENTS : assignment_history
    COURIERS ||--o{ COURIER_ASSIGNMENTS : takes
    ORDERS ||--|{ ORDER_STATUS_EVENTS : records

    USER_ACCOUNTS {
        int account_id PK
        string mobile_e164 AK
        string password_hash
        string role
    }
    CUSTOMER_PROFILES {
        string customer_id PK
        int account_id FK, AK
    }
    RESTAURANTS {
        int restaurant_id PK
        int owner_account_id FK, AK
        string licence_no AK
        int delivery_fee_santim
    }
    COURIERS {
        int courier_id PK
        int account_id FK, AK
    }
    REFRESH_SESSIONS {
        uuid refresh_session_id PK
        int account_id FK
        bytes token_hash AK
    }
    MENU_ITEMS {
        int menu_item_id PK
        int restaurant_id FK
        int price_santim
    }
    ORDERS {
        int order_id PK
        string customer_id FK
        int restaurant_id FK
        int amount_santim
    }
    ORDER_ITEMS {
        int order_id PK, FK
        int line_no PK
        int menu_item_id FK
        int unit_price_santim
    }
    COMPLAINTS {
        int complaint_id PK
        int order_id FK, AK
    }
    COURIER_ASSIGNMENTS {
        int assignment_id PK
        int order_id FK
        int courier_id FK
    }
    ORDER_STATUS_EVENTS {
        int order_id PK, FK
        int event_no PK
        int actor_account_id FK
        string status
    }
```

### Cardinality and optionality

Each account has zero or one customer profile, restaurant, and courier profile;
each such profile belongs to exactly one account. The role on the account
determines which profile is valid.

An account has zero or many refresh sessions. Each session belongs to exactly
one account. An account may be the actor for zero or many status events; an
event has zero or one actor because system-generated events have no account.

A customer places zero or many orders, and each order belongs to exactly one
customer. A restaurant receives zero or many orders and offers zero or many
menu items; each order and menu item belongs to exactly one restaurant.

Each order has one or more order lines and one or more status events; every
line and event belongs to exactly one order. A menu item appears in zero or
many order lines; each line refers to exactly one menu item. An order has zero
or one complaint, and each complaint belongs to exactly one order. An order
and a courier may each have zero or many assignment records over time; each
assignment belongs to exactly one of each.

## Relations (3NF)

Attributes below are `NOT NULL` unless marked `NULL`. Names use `snake_case`
in PostgreSQL; the API maps them to the contract's lower-camel-case JSON names.

### `user_accounts`

- `account_id integer PK GENERATED ALWAYS AS IDENTITY CHECK (account_id > 0)`
- `mobile_e164 text NOT NULL AK CHECK (mobile_e164 ~ '^\+251[79][0-9]{8}$')`
- `password_hash text NOT NULL CHECK (length(btrim(password_hash)) BETWEEN 1 AND 512)`
- `role text NOT NULL CHECK (role IN ('customer', 'restaurant', 'courier'))`
- `created_at_utc timestamptz NOT NULL DEFAULT transaction_timestamp()`

`mobile_e164` is unique. Passwords are stored only as password hashes.

### `customer_profiles`

- `customer_id text COLLATE "C" PK CHECK (length(customer_id) BETWEEN 1 AND 128)`
- `account_id integer NOT NULL FK -> user_accounts.account_id, AK`
- `created_at_utc timestamptz NOT NULL DEFAULT transaction_timestamp()`

`account_id` is unique, so an account can own at most one customer profile.

### `restaurants`

- `restaurant_id integer PK GENERATED ALWAYS AS IDENTITY CHECK (restaurant_id > 0)`
- `owner_account_id integer NOT NULL FK -> user_accounts.account_id, AK`
- `name text NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 120)`
- `area text NOT NULL CHECK (length(btrim(area)) BETWEEN 1 AND 80)`
- `licence_no text NOT NULL AK CHECK (length(btrim(licence_no)) BETWEEN 1 AND 64)`
- `delivery_fee_santim integer NOT NULL DEFAULT 0 CHECK (delivery_fee_santim BETWEEN 0 AND 100000000)`
- `is_open boolean NOT NULL DEFAULT false`

`owner_account_id` and `licence_no` are each unique.

### `couriers`

- `courier_id integer PK GENERATED ALWAYS AS IDENTITY CHECK (courier_id > 0)`
- `account_id integer NOT NULL FK -> user_accounts.account_id, AK`
- `is_active boolean NOT NULL DEFAULT true`

`account_id` is unique, so an account can own at most one courier profile.

### `refresh_sessions`

- `refresh_session_id uuid PK` (generated by the application)
- `account_id integer NOT NULL FK -> user_accounts.account_id`
- `token_hash bytea NOT NULL AK CHECK (octet_length(token_hash) = 32)`
- `created_at_utc timestamptz NOT NULL DEFAULT transaction_timestamp()`
- `expires_at_utc timestamptz NOT NULL CHECK (expires_at_utc > created_at_utc)`
- `revoked_at_utc timestamptz NULL CHECK (revoked_at_utc IS NULL OR revoked_at_utc >= created_at_utc)`

Only a SHA-256 hash of a refresh token is persisted; the raw bearer token is
never stored.

### `menu_items`

- `menu_item_id integer PK GENERATED ALWAYS AS IDENTITY CHECK (menu_item_id > 0)`
- `restaurant_id integer NOT NULL FK -> restaurants.restaurant_id`
- `name text NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 120)`
- `category text NOT NULL CHECK (length(btrim(category)) BETWEEN 1 AND 40)`
- `price_santim integer NOT NULL CHECK (price_santim BETWEEN 1 AND 100000000)`
- `description text NOT NULL DEFAULT '' CHECK (length(description) <= 1000)`
- `photo_storage_key text NULL CHECK (photo_storage_key IS NULL OR length(photo_storage_key) BETWEEN 1 AND 512)`
- `is_available boolean NOT NULL DEFAULT true`

Menu item names are not unique within a restaurant: a restaurant may offer
distinct items with the same displayed name.

### `orders`

- `order_id integer PK GENERATED ALWAYS AS IDENTITY CHECK (order_id > 0)`
- `customer_id text COLLATE "C" NOT NULL FK -> customer_profiles.customer_id`
- `restaurant_id integer NOT NULL FK -> restaurants.restaurant_id`
- `phone_e164 text NOT NULL CHECK (phone_e164 ~ '^\+251[79][0-9]{8}$')`
- `delivery_address text NOT NULL CHECK (length(btrim(delivery_address)) BETWEEN 5 AND 300)`
- `delivery_fee_santim integer NOT NULL CHECK (delivery_fee_santim BETWEEN 0 AND 100000000)`
- `amount_santim integer NOT NULL CHECK (amount_santim BETWEEN 1 AND 100000000)`

The API's `amountSantim` is the final order total: the delivery fee plus the
selected menu-item prices at placement. Its derivation is enforced at
transaction commit as described under [Integrity rules](#integrity-rules).
`placed_at_utc` and current status are read from the first and latest status
events respectively; they are not duplicated on this row.

### `order_items`

- `order_id integer PK, FK -> orders.order_id`
- `line_no smallint PK CHECK (line_no BETWEEN 1 AND 100)`
- `menu_item_id integer NOT NULL FK -> menu_items.menu_item_id`
- `item_name_snapshot text NOT NULL CHECK (length(btrim(item_name_snapshot)) BETWEEN 1 AND 120)`
- `unit_price_santim integer NOT NULL CHECK (unit_price_santim BETWEEN 1 AND 100000000)`
- `UNIQUE (order_id, menu_item_id)`

The primary key is `(order_id, line_no)`; `(order_id, menu_item_id)` is an
alternate candidate key. Each requested menu-item ID creates exactly one line,
matching the contract's unique `menuItemIds` array.

### `complaints`

- `complaint_id integer PK GENERATED ALWAYS AS IDENTITY CHECK (complaint_id > 0)`
- `order_id integer NOT NULL FK -> orders.order_id, AK`
- `text text NOT NULL CHECK (length(btrim(text)) BETWEEN 3 AND 2000)`
- `created_at_utc timestamptz NOT NULL DEFAULT transaction_timestamp()`

`order_id` is unique, allowing at most one complaint per order.

### `courier_assignments`

- `assignment_id integer PK GENERATED ALWAYS AS IDENTITY CHECK (assignment_id > 0)`
- `order_id integer NOT NULL FK -> orders.order_id`
- `courier_id integer NOT NULL FK -> couriers.courier_id`
- `assigned_at_utc timestamptz NOT NULL DEFAULT transaction_timestamp()`
- `unassigned_at_utc timestamptz NULL CHECK (unassigned_at_utc IS NULL OR unassigned_at_utc >= assigned_at_utc)`

Add partial unique indexes on `order_id` and `courier_id`, each with
`WHERE unassigned_at_utc IS NULL`, so an order and a courier can each have at
most one active assignment.

### `order_status_events`

- `order_id integer PK, FK -> orders.order_id`
- `event_no smallint PK CHECK (event_no > 0)`
- `status text NOT NULL CHECK (status IN ('placed', 'preparing', 'outForDelivery', 'delivered', 'cancelled'))`
- `changed_at_utc timestamptz NOT NULL DEFAULT transaction_timestamp()`
- `actor_account_id integer NULL FK -> user_accounts.account_id`

The primary key `(order_id, event_no)` is the per-order event sequence; the
first event is `placed`. Current order status is the status on the event with
the greatest `event_no`.

## Foreign-key delete rules

| Foreign key | Delete rule | Reason |
| --- | --- | --- |
| `customer_profiles.account_id -> user_accounts.account_id` | `RESTRICT` | Preserve the customer identity referenced by order history; disable or anonymize the account instead. |
| `restaurants.owner_account_id -> user_accounts.account_id` | `RESTRICT` | Require ownership transfer or restaurant archival before removing its account. |
| `couriers.account_id -> user_accounts.account_id` | `RESTRICT` | Preserve courier identity for historical assignments. |
| `refresh_sessions.account_id -> user_accounts.account_id` | `CASCADE` | Refresh sessions are revocable credentials with no independent history value. |
| `menu_items.restaurant_id -> restaurants.restaurant_id` | `RESTRICT` | Preserve the restaurant relationship for historical order lines; mark items unavailable instead. |
| `orders.customer_id -> customer_profiles.customer_id` | `RESTRICT` | Preserve customer attribution for financial records; anonymize rather than delete. |
| `orders.restaurant_id -> restaurants.restaurant_id` | `RESTRICT` | Preserve the restaurant on every placed order; archive rather than delete. |
| `order_items.order_id -> orders.order_id` | `RESTRICT` | Do not cascade-delete order lines or financial history. |
| `order_items.menu_item_id -> menu_items.menu_item_id` | `RESTRICT` | Preserve the referenced item identity; mark the menu item unavailable rather than delete it. |
| `complaints.order_id -> orders.order_id` | `RESTRICT` | Keep complaint evidence attached to its order. |
| `courier_assignments.order_id -> orders.order_id` | `RESTRICT` | Preserve assignment history for the order. |
| `courier_assignments.courier_id -> couriers.courier_id` | `RESTRICT` | Preserve the courier named in assignment history. |
| `order_status_events.order_id -> orders.order_id` | `RESTRICT` | Preserve the status audit trail for the order. |
| `order_status_events.actor_account_id -> user_accounts.account_id` | `SET NULL` | Preserve the event if its actor account is removed; retain the event time and status. |

## Integrity rules

These cross-row or cross-table rules require transaction logic or deferred
constraint triggers; ordinary column `CHECK` constraints cannot enforce them:

1. A customer, restaurant, or courier profile must reference an account whose
   `role` is respectively `customer`, `restaurant`, or `courier`. An account
   must not have a profile for a different role.
2. At commit, each new order has 1–100 order lines with contiguous
   `line_no` values beginning at 1. The referenced menu items must belong to
   the order's restaurant and be available at placement.
3. At commit,
   `orders.amount_santim = orders.delivery_fee_santim + SUM(order_items.unit_price_santim)`.
   The create-order handler computes this total from authoritative stored
   prices and rejects a mismatched request amount.
4. Each order has a first status event numbered 1 with status `placed`.
   Later events use consecutive numbers and only legal transitions:
   `placed -> preparing|cancelled`,
   `preparing -> outForDelivery|cancelled`, and
   `outForDelivery -> delivered|cancelled`. No events follow a terminal status.
5. Once an order is placed, its order lines and monetary snapshots are
   immutable. Status events and courier assignments record subsequent
   changes rather than overwriting the order's history.

## Key choices

| Relation | Primary key and why it is preferred | Other candidate key(s) |
| --- | --- | --- |
| `user_accounts` | `account_id`: stable internal reference even if a mobile number changes. | `mobile_e164` |
| `customer_profiles` | `customer_id`: stable opaque identifier used by the API. | `account_id` |
| `restaurants` | `restaurant_id`: stable reference if a licence is renewed or ownership changes. | `owner_account_id`, `licence_no` |
| `couriers` | `courier_id`: stable profile identifier separate from the account credential. | `account_id` |
| `refresh_sessions` | `refresh_session_id`: identifies a session without exposing its bearer token or hash. | `token_hash` |
| `menu_items` | `menu_item_id`: names can repeat and change within a restaurant. | None defined. |
| `orders` | `order_id`: stable public resource identifier; there is no natural unique order reference in this API. | None defined. |
| `order_items` | `(order_id, line_no)`: identifies a line within its owning order and preserves request order. | `(order_id, menu_item_id)` |
| `complaints` | `complaint_id`: stable complaint identity independent of the order key. | `order_id` |
| `courier_assignments` | `assignment_id`: identifies each historical assignment interval. | None defined. |
| `order_status_events` | `(order_id, event_no)`: each event is identified by its order-local sequence. | None defined. |

Generated IDs avoid using mutable names, phone numbers, or licence numbers as
primary keys. `order_items` and `order_status_events` use composite keys
because their sequence values are meaningful only within one parent order.

## Design note: deliberate denormalization

The current status is not copied onto `orders`; it is derived from the latest
`order_status_events` row. No restaurant-name cache or other live-value cache
is stored.

The following historical values intentionally preserve what was true when an
order was placed:

| Stored value | Authoritative source | What keeps it correct |
| --- | --- | --- |
| `orders.delivery_fee_santim` | `restaurants.delivery_fee_santim` at placement | The order-creation transaction copies the fee while reading the restaurant. It is an immutable historical snapshot; later restaurant fee changes must not rewrite placed orders. |
| `order_items.item_name_snapshot` and `unit_price_santim` | `menu_items.name` and `menu_items.price_santim` at placement | The same order transaction copies each selected item's current name and price. A deferred check validates the menu-item/restaurant relationship, and placed lines cannot be edited. Later menu edits do not change old receipts. |
| `orders.amount_santim` | The sum of the order-line price snapshots plus the delivery-fee snapshot | The handler computes the total, and a deferred constraint trigger verifies the equation at commit. The total and its component snapshots are immutable after placement. |

These copies are necessary for historical receipts and the API's agreed final
amount; they are snapshots, not values kept synchronized with later menu or
restaurant edits.
