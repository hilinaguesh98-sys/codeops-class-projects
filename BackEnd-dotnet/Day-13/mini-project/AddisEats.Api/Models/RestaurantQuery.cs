namespace AddisEats.Api.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Query filters for finding Addis Ababa restaurants.</summary>
public sealed class RestaurantQuery : IValidatableObject
{
    /// <summary>Filter by one neighborhood.</summary>
    /// <example>Bole</example>
    [StringLength(50, ErrorMessage = "Area cannot exceed 50 characters.")]
    public string? Area { get; set; }

    /// <summary>Filter by multiple neighborhoods.</summary>
    /// <example>["Bole","Piassa"]</example>
    [MaxLength(ApiLimits.MaxAreaFilters,
        ErrorMessage = "At most 10 area filters may be supplied.")]
    public List<string> Areas { get; set; } = [];

    /// <summary>Maximum delivery fee in Ethiopian birr.</summary>
    /// <example>35.00</example>
    [EtbAmount(ErrorMessage =
        "Maximum delivery fee must be positive and have no more than two decimal places.")]
    public decimal? MaxFeeEtb { get; set; }

    /// <summary>One-based result page.</summary>
    /// <example>1</example>
    public int Page { get; set; } = 1;

    /// <summary>Number of restaurants per page, from 1 to 100.</summary>
    /// <example>5</example>
    public int Limit { get; set; } = 10;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Areas is null || Areas.Any(area =>
                string.IsNullOrWhiteSpace(area) || area.Length > 50))
        {
            yield return new ValidationResult(
                "Each area filter must contain between 1 and 50 characters.",
                [nameof(Areas)]);
        }
    }
}