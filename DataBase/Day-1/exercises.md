# 1: Classify Ten Datasets

| No. | Dataset | Classification | Module 5 Storage | Justification |
|---|---|---|---|---|
| 1 | Order totals | Structured | Relational database | Order totals have fixed fields such as order ID, amount and date. |
| 2 | Dish photograph | Unstructured | Object storage | Photographs contain image data rather than tabular records. |
| 3 | Courier GPS trail | Semi-structured | Time-series/geospatial database | GPS records contain timestamps and location coordinates. |
| 4 | Restaurant opening hours | Structured | Relational database | Opening hours can be stored in predefined columns. |
| 5 | Support-call recording | Unstructured | Object storage | Audio recordings are media files without a fixed tabular structure. |
| 6 | TeleBirr settlement report | Structured | Relational database | Settlement information can be organized into transaction records. |
| 7 | Customer addresses | Structured | Relational database | Addresses can be separated into predefined fields. |
| 8 | Scanned CBE slip | Unstructured | Object storage | A scanned slip is an image or document file. |
| 9 | Delivery status events | Semi-structured | Document database or event store | Delivery events contain timestamps and flexible event details. |
| 10 | Menu prices | Structured | Relational database | Menu prices have predefined fields such as item name and price. |



## 2. Schema Extension

I added a deliveryWindow object containing startsAt and endsAt. Both fields are required when deliveryWindow is present.

I also added an optional instructions field with a maximum length of 140 characters.

```json
{
  "properties": {
    "deliveryWindow": {
      "type": "object",
      "properties": {
        "startsAt": {
          "type": "string",
          "format": "date-time"
        },
        "endsAt": {
          "type": "string",
          "format": "date-time"
        }
      },
      "required": ["startsAt", "endsAt"],
      "additionalProperties": false
    },
    "instructions": {
      "type": "string",
      "maxLength": 140
    }
  }
}
```

## 2. Valid Payload

```json
{
  "deliveryWindow": {
    "startsAt": "2026-12-30T08:00:00Z",
    "endsAt": "2026-12-30T10:00:00Z"
  },
  "instructions": "Please call when you arrive."
}
```

This payload passes because both delivery times are present and valid ISO-8601 UTC strings. The instructions are also below 140 characters.

## 3. Invalid Payload

```json
{
  "deliveryWindow": {
    "startsAt": "2026-12-30T08:00:00Z"
  },
  "instructions": "Please deliver carefully."
}
```

This payload fails because endsAt is missing.

The JSON Schema keyword that rejects it is required.

#  3: Break It on Purpose

I created five invalid payloads to test the JSON validator.

## Test 1: Trailing Comma

Payload:

```json
{"name":"Kitfo",}
```

Expected error: JSON syntax error because JSON does not allow trailing commas.

Actual error: [Write the validator error here]

## Test 2: Single Quotes

Payload:

```text
{'name':'Kitfo'}
```

Expected error: JSON syntax error because JSON requires double quotes.

Actual error: [Write the validator error here]

## Test 3: Money as a Float

Payload:

```json
{"price":410.50}
```

Expected error: Type error if the schema requires an integer.

Actual error: [Write the validator error here]

## Test 4: Out-of-Range Quantity

Payload:

```json
{"qty":1000}
```

Expected error: Range error if 1000 is greater than the maximum quantity allowed by the schema.

Actual error: [Write the validator error here]

## Test 5: Unexpected Property

Payload:

```json
{"name":"Kitfo","extra":"test"}
```

Expected error: Additional property error if additionalProperties is false.

Actual error: [Write the validator error here]

# 5: Translate CBE Payment Advice

## 1. Original XML

The original CBE XML payment advice is taken from Part 3 of the course material.

[Insert the original XML here.]

## 2. JSON Translation

```json
{
  "payment": {
    "currency": "ETB",
    "amount": 1255.00,
    "valueDate": "2026-12-30"
  }
}
```

## 3. Explanation of Canonical Forms

1. [Canonical form 1 from Part 3]
2. [Canonical form 2 from Part 3]
3. [Canonical form 3 from Part 3]
4. [Canonical form 4 from Part 3]
5. [Canonical form 5 from Part 3]
6. [Canonical form 6 from Part 3]

## 4. Important Fields

- Currency: The XML currency attribute becomes a JSON property.
- Value date: The XML date element becomes a JSON date field.
- Amount: The 1255.00 amount must follow the money representation defined by the canonical forms.
#  6: Trace the Conversions

## Selected API Endpoint

Endpoint: POST /orders

## Eight Conversion Steps

### Step 1: Client Request to HTTP Request

- Before: Client request data.
- After: HTTP request.
- Possible problem: Incorrect HTTP headers.

### Step 2: HTTP Request to JSON Text

- Before: HTTP request body.
- After: JSON text.
- Possible problem: Incorrect character encoding.

### Step 3: JSON Text to JSON Object

- Before: JSON text.
- After: JSON object.
- Possible problem: Invalid JSON syntax.

### Step 4: JSON Object to Validated Order Object

- Before: JSON object.
- After: Validated application object.
- Possible problem: Missing required fields.

### Step 5: Validated Object to Database Representation

- Before: Application object.
- After: Database record.
- Possible problem: Incorrect data types or money conversion.

### Step 6: Database Representation to Retrieved Object

- Before: Database record.
- After: Application object.
- Possible problem: Missing or incorrectly mapped fields.

### Step 7: Retrieved Object to Response JSON

- Before: Application object.
- After: JSON response.
- Possible problem: Incorrect date formatting or field names.

### Step 8: Response JSON to HTTP Response

- Before: JSON response body.
- After: HTTP response.
- Possible problem: Incorrect HTTP status code or content type.


