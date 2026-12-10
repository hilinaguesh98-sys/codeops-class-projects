using System.Globalization;
using System.Text.Encodings.Web;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class OrderConfirmedTemplateRenderer
{
    private static readonly TimeZoneInfo AddisAbabaTimeZone = FindAddisAbabaTimeZone();
    private readonly string _templateDirectory;

    public OrderConfirmedTemplateRenderer(string contentRootPath)
    {
        _templateDirectory = Path.Combine(contentRootPath, "Templates");
    }

    public EmailMessage Render(User customer, OrderPlacedEvent orderPlaced)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(orderPlaced);

        var order = orderPlaced.Order;
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["{{CustomerName}}"] = customer.Name,
            ["{{OrderId}}"] = order.Id.ToString(CultureInfo.InvariantCulture),
            ["{{TotalEtb}}"] = order.TotalEtb.ToString("F2", CultureInfo.InvariantCulture),
            ["{{PlacedOnLocal}}"] = TimeZoneInfo.ConvertTime(
                    order.PlacedOnUtc,
                    AddisAbabaTimeZone)
                .ToString("yyyy-MM-dd HH:mm:ss 'EAT'", CultureInfo.InvariantCulture)
        };
        var htmlValues = new Dictionary<string, string>(values, StringComparer.Ordinal)
        {
            ["{{CustomerName}}"] = HtmlEncoder.Default.Encode(customer.Name)
        };

        var textTemplate = File.ReadAllText(
            Path.Combine(_templateDirectory, "OrderConfirmed.txt"));
        var htmlTemplate = File.ReadAllText(
            Path.Combine(_templateDirectory, "OrderConfirmed.html"));

        return new EmailMessage(
            customer.EmailAddress,
            $"Order #{order.Id} confirmed",
            ReplacePlaceholders(htmlTemplate, htmlValues),
            ReplacePlaceholders(textTemplate, values));
    }

    private static string ReplacePlaceholders(
        string template,
        IReadOnlyDictionary<string, string> values)
    {
        foreach (var (placeholder, value) in values)
        {
            template = template.Replace(placeholder, value, StringComparison.Ordinal);
        }

        return template;
    }

    private static TimeZoneInfo FindAddisAbabaTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time");
        }
    }
}
