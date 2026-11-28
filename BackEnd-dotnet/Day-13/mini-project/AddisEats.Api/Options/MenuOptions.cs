using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Models;

namespace AddisEats.Api.Options;

/// <summary>Configuration for menu browsing.</summary>
public sealed class MenuOptions
{
    /// <summary>Number of menu items shown on a page when no page size is provided.</summary>
    /// <example>5</example>
    [Range(1, ApiLimits.MaxPageSize)]
    public int DefaultPageSize { get; set; } = 5;

    /// <summary>Server-controlled price for newly added menu items.</summary>
    [Range(typeof(decimal), "1", "100000")]
    public decimal NewItemPriceEtb { get; set; } = 100m;
}
