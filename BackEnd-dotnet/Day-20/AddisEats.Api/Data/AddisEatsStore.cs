using AddisEats.Api.Models;

namespace AddisEats.Api.Data;

public sealed class AddisEatsStore
{
    public IReadOnlyList<MenuItem> Menus { get; } =
    [
        new() { Id=1, Name="Doro Wat", Category="Traditional", PriceEtb=380, Description="Spiced chicken stew" },
        new() { Id=2, Name="Shiro", Category="Traditional", PriceEtb=220, Description="Ground chickpea stew" },
        new() { Id=3, Name="Tibs", Category="Traditional", PriceEtb=420, Description="Sautéed beef" },
        new() { Id=4, Name="Kitfo", Category="Traditional", PriceEtb=450, Description="Ethiopian minced beef" },
        new() { Id=5, Name="Beyaynetu", Category="Vegan", PriceEtb=280, Description="A selection of vegetarian dishes" },
        new() { Id=6, Name="Misir Wat", Category="Vegan", PriceEtb=180, Description="Red lentil stew" },
        new() { Id=7, Name="Shiro Fitfit", Category="Vegan", PriceEtb=200, Description="Shiro with injera" },
        new() { Id=8, Name="Avocado Juice", Category="Drinks", PriceEtb=120, Description="Fresh avocado juice" },
        new() { Id=9, Name="Spris", Category="Drinks", PriceEtb=130, Description="Layered fruit juice" },
        new() { Id=10, Name="Tella", Category="Drinks", PriceEtb=90, Description="Traditional fermented drink" },
        new() { Id=11, Name="Injera Pizza", Category="Fusion", PriceEtb=350, Description="Injera with seasoned toppings" },
        new() { Id=12, Name="Tibs Burger", Category="Fusion", PriceEtb=390, Description="Beef tibs burger" }
    ];

    public IReadOnlyList<Restaurant> Restaurants { get; } =
    [
        new(){Id=1,Name="Kategna",Area="Bole",DeliveryFeeEtb=90,IsOpen=true},
        new(){Id=2,Name="Habesha 2000",Area="Piassa",DeliveryFeeEtb=110,IsOpen=true},
        new(){Id=3,Name="Four Sisters",Area="Kazanchis",DeliveryFeeEtb=80,IsOpen=true},
        new(){Id=4,Name="Lemlem",Area="Megenagna",DeliveryFeeEtb=95,IsOpen=true},
        new(){Id=5,Name="Yod Abyssinia",Area="Bole",DeliveryFeeEtb=100,IsOpen=true},
        new(){Id=6,Name="Lucy Lounge",Area="Piassa",DeliveryFeeEtb=85,IsOpen=false},
        new(){Id=7,Name="Taitu",Area="Kazanchis",DeliveryFeeEtb=75,IsOpen=true},
        new(){Id=8,Name="Tomas",Area="Megenagna",DeliveryFeeEtb=105,IsOpen=true},
        new(){Id=9,Name="Mama Fresh",Area="Bole",DeliveryFeeEtb=70,IsOpen=true},
        new(){Id=10,Name="Flamingo",Area="Piassa",DeliveryFeeEtb=120,IsOpen=true},
        new(){Id=11,Name="Axum",Area="Kazanchis",DeliveryFeeEtb=88,IsOpen=false},
        new(){Id=12,Name="Enat Kitchen",Area="Megenagna",DeliveryFeeEtb=92,IsOpen=true}
    ];

    public List<Order> Orders { get; } = [];
    public List<AppUser> Users { get; } = [];
    public Dictionary<string, (int UserId, DateTimeOffset Expiry)> RefreshTokens { get; } = [];
}
