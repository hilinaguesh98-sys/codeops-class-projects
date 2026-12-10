namespace AddisEats.Api.Services;

public sealed class RetryingEmailSender : IEmailSender
{
    private readonly IEmailSender _inner;
    private readonly TimeSpan _initialDelay;
    private readonly int _maxAttempts;

    public RetryingEmailSender(
        IEmailSender inner,
        TimeSpan? initialDelay = null,
        int maxAttempts = 3)
    {
        ArgumentNullException.ThrowIfNull(inner);
        if (maxAttempts < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        }

        _inner = inner;
        _initialDelay = initialDelay ?? TimeSpan.FromMilliseconds(100);
        if (_initialDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(initialDelay));
        }

        _maxAttempts = maxAttempts;
    }

    public async Task SendAsync(
        EmailMessage message,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var delay = _initialDelay;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _inner.SendAsync(message, idempotencyKey, cancellationToken);
                return;
            }
            catch (TimeoutException) when (attempt < _maxAttempts)
            {
                await Task.Delay(delay, cancellationToken);
                delay = TimeSpan.FromTicks(
                    delay.Ticks > TimeSpan.MaxValue.Ticks / 2
                        ? TimeSpan.MaxValue.Ticks
                        : delay.Ticks * 2);
            }
        }
    }
}
