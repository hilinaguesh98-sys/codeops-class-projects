using AddisEats.Api.Models;
using AddisEats.Api.Services;
using AddisEats.OrderBook.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AddisEats.Api.Tests;

public sealed class OrderNotificationTests
{
    [Fact]
    public async Task OrderPlaced_retries_timeouts_and_writes_one_safe_email()
    {
        var apiRoot = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "../../../../AddisEats.Api"));
        var senderRoot = Path.Combine(
            Path.GetTempPath(),
            "AddisEats.Api.Tests",
            Guid.NewGuid().ToString("N"));
        try
        {
        var customerStore = new UserStore();
        const string customerName = "<script>alert('x')</script>";
        Assert.True(customerStore.TryRegister(
            customerName,
            "seeded.customer@example.test",
            "0912345678",
            "not-a-real-password",
            out var customer));
        Assert.NotNull(customer);

        var fileSender = new FileEmailSender(senderRoot);
        var senderWithLostAcknowledgements = new TimeoutAfterDeliveryEmailSender(fileSender);
        var retryingSender = new RetryingEmailSender(
            senderWithLostAcknowledgements,
            TimeSpan.Zero);
        var notificationHandler = new OrderPlacedNotificationHandler(
            customerStore,
            new OrderConfirmedTemplateRenderer(apiRoot),
            retryingSender,
            NullLogger<OrderPlacedNotificationHandler>.Instance,
            new HttpContextAccessor());
        var orderService = new OrderService(new OneItemMenuService());
        orderService.OrderPlaced += notificationHandler.HandleAsync;

        var result = await orderService.PlaceAsync(
            new CreateOrderRequest
            {
                DeliveryAddress = "Bole, Addis Ababa",
                Items = [new OrderLineRequest { MenuItemId = 1, Quantity = 1 }]
            },
            restaurantId: 1,
            customer.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, senderWithLostAcknowledgements.Attempts);

        var outboxFiles = Directory.GetFiles(
            Path.Combine(senderRoot, "outbox"),
            "*.eml");
        Assert.Single(outboxFiles);

        var eml = await File.ReadAllTextAsync(outboxFiles[0]);
        var textBody = DecodeBody(eml, "Content-Type: text/plain; charset=utf-8");
        var htmlBody = DecodeBody(eml, "Content-Type: text/html; charset=utf-8");
        Assert.Contains("Total: ETB 245.50", textBody);
        var addisTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        var expectedLocalTime = TimeZoneInfo.ConvertTime(
                result.Value!.PlacedOnUtc,
                addisTimeZone)
            .ToString("yyyy-MM-dd HH:mm:ss 'EAT'");
        Assert.Contains(
            $"Placed on: {expectedLocalTime} (Addis Ababa)",
            textBody);
        Assert.Contains("&lt;script&gt;alert(&#x27;x&#x27;)&lt;/script&gt;", htmlBody);
        Assert.DoesNotContain("<script>", htmlBody);
        }
        finally
        {
            if (Directory.Exists(senderRoot))
            {
                Directory.Delete(senderRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void Order_confirmed_sms_body_has_expected_character_count()
    {
        var sms = OrderConfirmedSmsRenderer.Render(
            "Abebe",
            new OrderDto { Id = 42, TotalEtb = 245m });

        Assert.Equal(
            "Hi Abebe, your AddisEats order #42 is confirmed. Total: ETB 245.00. Thank you!",
            sms);
        Assert.Equal(78, sms.Length);
    }

    private static string DecodeBody(string eml, string contentType)
    {
        var sectionStart = eml.IndexOf(contentType, StringComparison.Ordinal);
        Assert.True(sectionStart >= 0);
        var bodyStart = eml.IndexOf("\r\n\r\n", sectionStart, StringComparison.Ordinal);
        Assert.True(bodyStart >= 0);
        bodyStart += 4;
        var bodyEnd = eml.IndexOf("\r\n--addiseats-", bodyStart, StringComparison.Ordinal);
        Assert.True(bodyEnd > bodyStart);
        var encoded = eml[bodyStart..bodyEnd].Replace("\r\n", string.Empty);
        return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
    }

    private sealed class OneItemMenuService : IMenuService
    {
        private static readonly MenuItem MenuItem = new(1, "Special", "Main", 245.50m);

        public Result<IReadOnlyList<MenuItem>> GetMenuItems(string? category = null) =>
            Result<IReadOnlyList<MenuItem>>.Success([MenuItem]);

        public Result<IReadOnlyList<MenuItem>> GetMenuPage(
            string? category,
            int pageNumber,
            int pageSize) =>
            Result<IReadOnlyList<MenuItem>>.Success([MenuItem]);

        public Result<MenuItem> GetMenuItemById(int id) =>
            id == MenuItem.Id
                ? Result<MenuItem>.Success(MenuItem)
                : Result<MenuItem>.Failure("MENU_ITEM_NOT_FOUND", "Missing menu item.");

        public Result<MenuItem> AddMenuItem(string name, string category, decimal price) =>
            Result<MenuItem>.Success(new MenuItem(2, name, category, price));
    }

    private sealed class TimeoutAfterDeliveryEmailSender(IEmailSender inner) : IEmailSender
    {
        public int Attempts { get; private set; }

        public async Task SendAsync(
            EmailMessage message,
            string idempotencyKey,
            CancellationToken cancellationToken = default)
        {
            Attempts++;
            await inner.SendAsync(message, idempotencyKey, cancellationToken);
            if (Attempts <= 2)
            {
                throw new TimeoutException("Simulated lost delivery acknowledgement.");
            }
        }
    }
}
