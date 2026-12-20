namespace AddisEats.Api.Models;

public sealed class MenuItem
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public decimal PriceEtb { get; init; }
    public string Description { get; init; } = string.Empty;
    public string? PhotoPath { get; set; }
}
