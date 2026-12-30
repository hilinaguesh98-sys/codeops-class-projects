# Exercise 1: Name the Keys

## 1. Customers Relation

Candidate keys:
- customer_id
- email
- phone_number

Primary key: customer_id

Reason: I choose customer_id because it is a stable unique identifier and customer email addresses or phone numbers may change.

## 2. Restaurants Relation

Candidate keys:
- restaurant_id
- registration_number

Primary key: restaurant_id

Reason: I choose restaurant_id because it is a simple, stable identifier for each restaurant.

## 3. Menu Items Relation

Candidate keys:
- menu_item_id
- restaurant_id combined with item_name

Primary key: menu_item_id

Reason: I choose menu_item_id because different restaurants may sell dishes with the same name, so a surrogate key avoids depending on a multi-column natural key.

## 4. Orders Relation

Candidate keys:
- order_id
- order_reference

Primary key: order_id

Reason: I choose order_id because it uniquely identifies each order and is easy to reference from other tables.

## 5. Order Items Relation

Candidate keys:
- order_item_id
- order_id combined with menu_item_id

Primary key: order_item_id

Reason: I choose order_item_id because it provides a simple identifier for each order line.

## 6. Payments Relation

Candidate keys:
- payment_id
- transaction_reference

Primary key: payment_id

Reason: I choose payment_id because it is a stable internal identifier, while transaction references may come from different payment providers.
# Exercise 2: Diagnose the Delivery-Tracking Table

## Original Relation

tracking(
order_id,
courier_name,
courier_phone,
event_at,
status,
area_name,
area_code
)

## 1. Functional Dependencies

I assume the composite primary key is (order_id, event_at).

The functional dependencies are:

- (order_id, event_at) determines status, courier_name and area_code.
- courier_name determines courier_phone.
- area_code determines area_name.

## 2. Normal Form Violations

### First Normal Form (1NF)

The table satisfies 1NF if every column contains one atomic value and there are no repeating groups.

If a column contains multiple phone numbers or multiple statuses, it violates 1NF.

### Second Normal Form (2NF)

A partial dependency occurs when a non-key attribute depends on only part of a composite primary key.

If courier_name or area_code is determined by order_id alone, it violates 2NF.

For this decomposition, I assume courier and area are associated with the order rather than independently determined by the event timestamp.

### Third Normal Form (3NF)

The table violates 3NF because it contains transitive dependencies:

- courier_name → courier_phone
- area_code → area_name

These attributes describe couriers and areas rather than the tracking event itself.

## 3. Relations After Normalization to 3NF

### Orders

orders(
order_id PRIMARY KEY
)

### Couriers

couriers(
courier_id PRIMARY KEY,
courier_name,
courier_phone
)

### Areas

areas(
area_code PRIMARY KEY,
area_name
)

### Tracking Events

tracking_events(
order_id,
event_at,
courier_id,
status,
area_code,
PRIMARY KEY(order_id, event_at),
FOREIGN KEY(order_id) REFERENCES orders(order_id),
FOREIGN KEY(courier_id) REFERENCES couriers(courier_id),
FOREIGN KEY(area_code) REFERENCES areas(area_code)
)

# Exercise 3: Resolve Two Many-to-Many Relationships

## 1. Courier and Order Relationship

A courier can be assigned to many orders, and an order can be assigned to different couriers.

This is a many-to-many relationship.

To resolve it, I create a junction table called courier_assignments.

### Courier Assignments

courier_assignments(
assignment_id PRIMARY KEY,
courier_id FOREIGN KEY,
order_id FOREIGN KEY,
assigned_at,
unassigned_at,
assignment_status
)

### Explanation

- assignment_id uniquely identifies each assignment.
- courier_id identifies the courier.
- order_id identifies the order.
- assigned_at records when the courier was assigned.
- unassigned_at records when the assignment ended.
- assignment_status records whether the assignment is active or completed.

The assignment dates and status belong to the relationship because they describe the courier's assignment to a particular order.

## 2. Restaurant and Promotion Relationship

A restaurant can have many promotions, and a promotion can run at many restaurants.

This is another many-to-many relationship.

To resolve it, I create a junction table called restaurant_promotions.

### Restaurant Promotions

restaurant_promotions(
restaurant_id FOREIGN KEY,
promotion_id FOREIGN KEY,
start_at,
end_at,
restaurant_discount_santim,
is_active,
PRIMARY KEY(restaurant_id, promotion_id)
)

### Explanation

- restaurant_id identifies the restaurant.
- promotion_id identifies the promotion.
- start_at records when the promotion starts at that restaurant.
- end_at records when it ends.
- restaurant_discount_santim records the restaurant-specific discount amount.
- is_active indicates whether the promotion is active at that restaurant.

The start date, end date, discount and active status belong to the relationship because they can differ between restaurants participating in the same promotion.

# Exercise 4: Crow's-Foot ER Diagram

## 1. Entity Relationship Diagram

The following diagram shows the seven main entities and the junction tables used to resolve many-to-many relationships.

```mermaid
erDiagram
    CUSTOMERS ||--o{ ORDERS : places
    RESTAURANTS ||--o{ ORDERS : receives
    RESTAURANTS ||--|{ MENU_ITEMS : offers
    ORDERS ||--|{ ORDER_ITEMS : contains
    MENU_ITEMS ||--o{ ORDER_ITEMS : appears_in
    ORDERS ||--o{ PAYMENTS : has
    COURIERS ||--o{ COURIER_ASSIGNMENTS : receives
    ORDERS ||--o{ COURIER_ASSIGNMENTS : assigned_through
    RESTAURANTS ||--o{ RESTAURANT_PROMOTIONS : participates_in
    PROMOTIONS ||--o{ RESTAURANT_PROMOTIONS : applies_through

    CUSTOMERS {
        int customer_id PK
        string name
        string email
    }

    RESTAURANTS {
        int restaurant_id PK
        string restaurant_name
    }

    MENU_ITEMS {
        int menu_item_id PK
        int restaurant_id FK
        string item_name
        int price_santim
    }

    ORDERS {
        int order_id PK
        int customer_id FK
        int restaurant_id FK
        string status
    }

    ORDER_ITEMS {
        int order_item_id PK
        int order_id FK
        int menu_item_id FK
        int quantity
    }

    PAYMENTS {
        int payment_id PK
        int order_id FK
        int amount_santim
        string currency
    }

    COURIERS {
        int courier_id PK
        string courier_name
        string courier_phone
    }

    COURIER_ASSIGNMENTS {
        int assignment_id PK
        int courier_id FK
        int order_id FK
        datetime assigned_at
        datetime unassigned_at
        string assignment_status
    }

    PROMOTIONS {
        int promotion_id PK
        string promotion_name
    }

    RESTAURANT_PROMOTIONS {
        int restaurant_id PK, FK
        int promotion_id PK, FK
        datetime start_at
        datetime end_at
        int restaurant_discount_santim
    }
```

## 2. Relationship Explanations

### Customers and Orders

A customer can place zero or many orders.

Each order must belong to exactly one customer.

### Restaurants and Orders

A restaurant can receive zero or many orders.

Each order belongs to exactly one restaurant.

### Restaurants and Menu Items

A restaurant must have one or many menu items.

Each menu item belongs to exactly one restaurant.

### Orders and Order Items

An order must contain one or many order items.

Each order item belongs to exactly one order.

### Menu Items and Order Items

A menu item can appear in zero or many order items.

Each order item references exactly one menu item.

### Orders and Payments

An order can have zero or many payment records.

Each payment record belongs to exactly one order.

### Couriers and Courier Assignments

A courier can have zero or many assignment records.

Each assignment record belongs to exactly one courier.

### Orders and Courier Assignments

An order can have zero or many courier assignments over time.

Each assignment record belongs to exactly one order.

### Restaurants and Restaurant Promotions

A restaurant can participate in zero or many promotions.

Each restaurant-promotion record belongs to exactly one restaurant.

### Promotions and Restaurant Promotions

A promotion can be offered by zero or many restaurants.

Each restaurant-promotion record refers to exactly one promotion.
# Exercise 5: Justify One Denormalization

## 1. Selected Denormalization

I choose to duplicate the restaurant name in the orders table.

Normally, the restaurant name is stored in the restaurants table. However, I also store a copy in the orders table.

Example:

restaurants(
restaurant_id,
restaurant_name
)

orders(
order_id,
restaurant_id,
restaurant_name_cache,
customer_id,
status
)

## 2. Reason for Denormalization

I choose this denormalization because customers frequently view their order history.

Without duplication, the application must join the orders table with the restaurants table to retrieve the restaurant name.

By storing restaurant_name_cache in orders, the application can retrieve the order and restaurant name more quickly.

## 3. Read Path

The customer requests their order history.

The application reads:

orders(
order_id,
restaurant_name_cache,
status
)

This reduces the need for a join when displaying the restaurant name.

## 4. Authoritative Copy

The authoritative copy is restaurant_name in the restaurants table.

The restaurant_name_cache in the orders table is the duplicated copy.

## 5. Keeping the Copies in Sync

I use a database trigger or a transaction-based update mechanism.

When the restaurant name changes, the database updates the corresponding cached names in the orders table in the same transaction.

This keeps the duplicated values consistent with the authoritative restaurant record.
# Exercise 6: Choose the Transaction Isolation Level

## 1. Courier Marking an Order Delivered

Chosen isolation level: READ COMMITTED

Reason:

When a courier marks an order as delivered, the transaction should only see committed data.

The application should check that the order is currently out for delivery before updating its status.

A conditional update prevents an already completed order from being marked delivered again.

Example:

```sql
UPDATE orders
SET status = 'delivered'
WHERE order_id = 101
AND status = 'out_for_delivery';
```

This avoids unnecessary locking while ensuring that the update only happens when the order is in the correct state.

## 2. Dashboard Summing Yesterday's Totals

Chosen isolation level: REPEATABLE READ

Reason:

The dashboard calculates yesterday's total sales from many payment records.

Repeatable Read provides a consistent view of the data during the calculation, depending on the database's implementation.

This prevents the dashboard from reading different committed versions of the same data during repeated queries.

A read-only transaction can be used for the calculation.

## 3. Decrementing the Last Portion of Doro Wat

Chosen isolation level: SERIALIZABLE

Reason:

Two customers might try to order the last portion of doro wat at the same time.

Serializable isolation prevents concurrent transactions from producing an invalid inventory result.

Only one transaction should successfully reserve the final portion.

If a transaction fails because of a serialization conflict, the application should retry it.

This protects the restaurant from selling more food than it has available.

## 4. Customer Viewing Their Own Order History

Chosen isolation level: READ COMMITTED

Reason:

A customer viewing their order history only needs to see committed orders.

Read Committed prevents the customer from seeing uncommitted changes made by other transactions.

It also avoids the extra locking overhead of stronger isolation levels.


Different operations require different isolation levels.

Read Committed is suitable for ordinary order updates and order-history viewing. Repeatable Read is useful for consistent dashboard calculations, while Serializable provides stronger protection for critical inventory operations.