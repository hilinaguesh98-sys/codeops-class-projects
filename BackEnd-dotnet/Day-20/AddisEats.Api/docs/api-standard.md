# Addis Eats API standard

## Data contract

All request and response bodies are UTF-8 JSON unless an endpoint explicitly
documents another media type. JSON property names use lower camel case. The
create-order request is defined by [`order.schema.json`](../order.schema.json);
the valid and invalid examples are in [`fixtures/`](../fixtures/).

### Canonical forms

| Concept | Canonical form | Example |
| --- | --- | --- |
| Identifiers | Restaurant and menu-item IDs are positive JSON integers. Customer IDs are case-sensitive strings of 1–128 characters. | `42`; `"customer-7"` |
| Money | Integer santim, never a decimal amount. Pair every amount with the ISO 4217 currency code `ETB`. Divide by 100 only for display. | `"amountSantim": 18500, "currency": "ETB"` |
| Timestamps | RFC 3339 UTC timestamp with the `Z` suffix. | `"2026-03-14T08:22:41Z"` |
| Phone numbers | Ethiopian mobile numbers in E.164 form: `+251` followed by `9` or `7` and eight digits. | `"+251911234567"` |
| Order status | Lower camel case; the allowed values are `placed`, `preparing`, `outForDelivery`, `delivered`, and `cancelled`. | `"status": "outForDelivery"` |
| Menu-item collections | `menuItemIds` is an array of unique, positive integer IDs, in the order selected, with 1–100 entries. | `[12, 42]` |

### Create-order request

`POST /api/v1/orders` accepts a JSON object with exactly these properties:

| Property | Type and constraints |
| --- | --- |
| `restaurantId` | Required positive integer. |
| `customerId` | Required case-sensitive string, 1–128 characters. |
| `phone` | Required E.164 Ethiopian mobile number. |
| `deliveryAddress` | Required string, 5–300 characters. |
| `amountSantim` | Required integer, 1–100,000,000 santim (ETB 0.01–1,000,000.00); the final total including the restaurant's delivery fee. |
| `currency` | Required string; the only allowed value is `ETB`. |
| `menuItemIds` | Required array of 1–100 unique positive integer IDs. |

The server calculates the expected total from the selected menu-item prices and
the restaurant's delivery fee at placement; it rejects a request whose
`amountSantim` does not match.

Unknown properties are rejected. `order.schema.json` is the authoritative
machine-readable definition.

### Validation errors

A request that fails body validation returns HTTP `422 Unprocessable Entity`
with this envelope:

```json
{
  "code": "VALIDATION_FAILED",
  "message": "Request validation failed.",
  "fieldErrors": [
    {
      "pointer": "/phone",
      "rule": "pattern"
    }
  ]
}
```

`code` is the stable machine-readable error code, `message` is a
human-readable summary, and `fieldErrors` identifies each invalid value.
Each `pointer` is an RFC 6901 JSON Pointer into the submitted request, and
`rule` names the failed JSON Schema keyword. Multiple independent failures
may be returned together.

### One menu item in three formats

| JSON | XML | CSV |
| --- | --- | --- |
| `{"id":42,"name":"Shiro Wot","category":"Main","priceSantim":18500,"currency":"ETB","description":"Chickpea stew with spiced butter."}` | `<menuItem><id>42</id><name>Shiro Wot</name><category>Main</category><priceSantim>18500</priceSantim><currency>ETB</currency><description>Chickpea stew with spiced butter.</description></menuItem>` | Header: `id,name,category,priceSantim,currency,description`<br>Row: `42,Shiro Wot,Main,18500,ETB,Chickpea stew with spiced butter.` |
