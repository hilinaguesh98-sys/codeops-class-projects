namespace AddisEats.Api.Services;

public sealed record EmailMessage
{
    public EmailMessage(string to, string subject, string htmlBody, string textBody)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentNullException.ThrowIfNull(htmlBody);
        ArgumentNullException.ThrowIfNull(textBody);

        To = to;
        Subject = subject;
        HtmlBody = htmlBody;
        TextBody = textBody;
    }

    public string To { get; }
    public string Subject { get; }
    public string HtmlBody { get; }
    public string TextBody { get; }
}

public interface IEmailSender
{
    Task SendAsync(
        EmailMessage message,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}
