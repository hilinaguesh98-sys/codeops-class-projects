namespace AddisEats.Api.Notifications;

public sealed record EmailMessage(string To, string Subject, string HtmlBody, string TextBody);
public sealed record OrderPlaced(int OrderId, string CustomerId, decimal AmountEtb);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public sealed class FileEmailSender(IHostEnvironment environment) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var outbox = Path.Combine(environment.ContentRootPath, "outbox");
        Directory.CreateDirectory(outbox);
        var safeId = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
        var path = Path.Combine(outbox, $"{DateFormatUtc()}-{safeId}.eml");
        var content = $"To: {message.To}\nSubject: {message.Subject}\n\nHTML:\n{message.HtmlBody}\n\nTEXT:\n{message.TextBody}";
        await File.WriteAllTextAsync(path, content, cancellationToken);
    }

    private static string DateFormatUtc() => DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
}
