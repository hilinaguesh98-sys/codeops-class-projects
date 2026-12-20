using System.Threading.Channels;

namespace AddisEats.Api.Notifications;

public sealed class NotificationQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(
        new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.Wait });
    public ChannelReader<EmailMessage> Reader => _channel.Reader;
    public ValueTask EnqueueAsync(EmailMessage message, CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(message, cancellationToken);
}

public sealed class NotificationWorker(NotificationQueue queue, IEmailSender emailSender) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await emailSender.SendAsync(message, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                // The queue remains alive and can process later work.
                Console.Error.WriteLine($"Email delivery failed: {exception.Message}");
            }
        }
    }
}
