using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace AddisEats.Api.Services;

public sealed class FileEmailSender : IEmailSender
{
    private readonly string _outboxPath;

    public FileEmailSender(string contentRootPath)
    {
        _outboxPath = Path.Combine(contentRootPath, "outbox");
    }

    public async Task SendAsync(
        EmailMessage message,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        cancellationToken.ThrowIfCancellationRequested();

        var recipient = new MailAddress(message.To).Address;
        if (message.Subject.Contains('\r') || message.Subject.Contains('\n'))
        {
            throw new ArgumentException("Email subject cannot contain line breaks.", nameof(message));
        }

        Directory.CreateDirectory(_outboxPath);

        var keyHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(idempotencyKey))).ToLowerInvariant();
        var messagePath = Path.Combine(_outboxPath, $"{keyHash}.eml");
        if (File.Exists(messagePath))
        {
            return;
        }

        var boundary = $"addiseats-{keyHash}";
        var messageId = $"<{keyHash}@addiseats.local>";
        var subject = Convert.ToBase64String(Encoding.UTF8.GetBytes(message.Subject));
        var eml = new StringBuilder()
            .AppendLine("From: AddisEats <no-reply@addiseats.local>")
            .AppendLine($"To: {recipient}")
            .AppendLine($"Subject: =?utf-8?B?{subject}?=")
            .AppendLine($"Message-ID: {messageId}")
            .AppendLine("MIME-Version: 1.0")
            .AppendLine($"Content-Type: multipart/alternative; boundary=\"{boundary}\"")
            .AppendLine()
            .AppendLine($"--{boundary}")
            .AppendLine("Content-Type: text/plain; charset=utf-8")
            .AppendLine("Content-Transfer-Encoding: base64")
            .AppendLine()
            .AppendLine(EncodeBody(message.TextBody))
            .AppendLine($"--{boundary}")
            .AppendLine("Content-Type: text/html; charset=utf-8")
            .AppendLine("Content-Transfer-Encoding: base64")
            .AppendLine()
            .AppendLine(EncodeBody(message.HtmlBody))
            .AppendLine($"--{boundary}--")
            .ToString();

        var temporaryPath = Path.Combine(
            _outboxPath,
            $"{keyHash}.{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(
                temporaryPath,
                eml,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                cancellationToken);
            try
            {
                File.Move(temporaryPath, messagePath);
            }
            catch (IOException) when (File.Exists(messagePath))
            {
                // Another concurrent delivery already committed this idempotency key.
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static string EncodeBody(string body) =>
        Convert.ToBase64String(
            Encoding.UTF8.GetBytes(body),
            Base64FormattingOptions.InsertLineBreaks);
}
