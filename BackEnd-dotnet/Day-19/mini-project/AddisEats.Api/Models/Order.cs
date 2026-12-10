namespace AddisEats.Api.Models;

using System.ComponentModel.DataAnnotations;

public enum OrderStatus
{
    Pending,
    Accepted,
    Completed,
    Cancelled
}

/// <summary>Delivery and item details required to place an order.</summary>
public sealed class CreateOrderRequest : IValidatableObject
{
    /// <summary>Delivery address in Addis Ababa.</summary>
    /// <example>Bole, Addis Ababa, near Edna Mall</example>
    [Required(ErrorMessage = "Delivery address is required.")]
    [MinLength(5, ErrorMessage = "Delivery address must contain at least 5 characters.")]
    [StringLength(200, ErrorMessage = "Delivery address cannot exceed 200 characters.")]
    public string DeliveryAddress { get; init; } = string.Empty;

    /// <summary>Menu items and quantities requested.</summary>
    /// <example>[{"menuItemId":2,"quantity":1}]</example>
    [Required(ErrorMessage = "At least one order line is required.")]
    [MinLength(1, ErrorMessage = "At least one order line is required.")]
    [MaxLength(ApiLimits.MaxOrderLines,
        ErrorMessage = "An order cannot contain more than 20 distinct menu items.")]
    public List<OrderLineRequest> Items { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var units = Items?.Sum(item => item.Quantity) ?? 0;
        if (units > 20)
        {
            yield return new ValidationResult(
                "An order cannot contain more than 20 units.",
                [nameof(Items)]);
        }

    }
}

/// <summary>A menu item and quantity within an order.</summary>
public sealed class OrderLineRequest
{
    /// <summary>Identifier of the menu item.</summary>
    /// <example>2</example>
    [Range(1, int.MaxValue, ErrorMessage = "Menu item ID must be a positive integer.")]
    public int MenuItemId { get; init; }

    /// <summary>Number of portions requested.</summary>
    /// <example>1</example>
    [Range(1, 20, ErrorMessage = "Quantity must be between 1 and 20.")]
    public int Quantity { get; init; } = 1;
}

/// <summary>Requested status transition for an order.</summary>
public sealed class UpdateOrderStatusRequest : IValidatableObject
{
    /// <summary>New order status.</summary>
    /// <example>Accepted</example>
    [Required(ErrorMessage = "Order status is required.")]
    [EnumDataType(typeof(OrderStatus), ErrorMessage =
        "Status must be Pending, Accepted, Completed, or Cancelled.")]
    public OrderStatus? Status { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status == OrderStatus.Pending)
        {
            yield return new ValidationResult(
                "Pending is not a valid status transition for this endpoint.",
                [nameof(Status)]);
        }
    }
}

/// <summary>Order details returned by the AddisEats API.</summary>
public sealed record OrderDto
{
    /// <summary>Unique order identifier.</summary>
    /// <example>104</example>
    public int Id { get; init; }

    /// <summary>Restaurant preparing the order.</summary>
    /// <example>1</example>
    public int RestaurantId { get; init; }

    /// <summary>Server-calculated order total in Ethiopian birr.</summary>
    /// <example>500.00</example>
    public decimal TotalEtb { get; init; }

    /// <summary>Current order status.</summary>
    /// <example>Pending</example>
    public OrderStatus Status { get; init; }

    /// <summary>UTC instant at which the order was placed.</summary>
    public DateTimeOffset PlacedOnUtc { get; init; }
}