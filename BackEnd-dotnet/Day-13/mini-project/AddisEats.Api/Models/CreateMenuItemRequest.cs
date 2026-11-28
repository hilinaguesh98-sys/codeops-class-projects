using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models;

/// <summary>Dish details for adding an item to an AddisEats menu.</summary>
public sealed class CreateMenuItemRequest
{
    /// <summary>Name of the prepared dish.</summary>
    /// <example>Doro Wot</example>
    [Required(ErrorMessage = "Menu item name is required.")]
    [StringLength(100, MinimumLength = 2,
        ErrorMessage = "Menu item name must contain between 2 and 100 characters.")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Menu category.</summary>
    /// <example>Stew</example>
    [Required(ErrorMessage = "Menu category is required.")]
    [StringLength(50, MinimumLength = 2,
        ErrorMessage = "Menu category must contain between 2 and 50 characters.")]
    public string Category { get; init; } = string.Empty;
}
