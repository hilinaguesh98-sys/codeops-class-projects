namespace AddisEats.Api.Options;

public sealed class MenuOptions
{
    public const string SectionName = "Menu";
    public int DefaultPageSize { get; init; } = 10;
    public decimal MaximumPriceEtb { get; init; } = 10000;
}

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; init; } = "AddisEats";
    public string Audience { get; init; } = "AddisEats.Client";
    public int AccessTokenMinutes { get; init; } = 15;
}
