namespace AddisEats.Api.Models;

public static class ApiLimits
{
    public const int MaxRequestBodyBytes = 65_536;
    public const int MaxPageNumber = 10_000;
    public const int MaxPageSize = 100;
    public const int MaxAreaFilters = 10;
    public const int MaxOrderLines = 20;
    public const int MaxMenuItems = 100;
    public const int MaxStoredOrders = 10_000;
}
