using System.Globalization;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public static class OrderConfirmedSmsRenderer
{
    public static string Render(string customerName, OrderDto order) =>
        string.Format(
            CultureInfo.InvariantCulture,
            "Hi {0}, your AddisEats order #{1} is confirmed. Total: ETB {2:F2}. Thank you!",
            customerName,
            order.Id,
            order.TotalEtb);
}
