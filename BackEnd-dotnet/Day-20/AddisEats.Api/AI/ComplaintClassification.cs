namespace AddisEats.Api.AI;

public enum ComplaintCategory { Delivery, Payment, FoodQuality, Service, AppIssue, Safety, Other }

public sealed record Classification(ComplaintCategory Category, double Confidence);
public interface IAiClient
{
    Task<Result<Classification>> ClassifyComplaintAsync(string complaint, CancellationToken cancellationToken);
}

public sealed record Result<T>(bool IsSuccess, T? Value, Models.Error? Error);

public sealed class FakeAiClient : IAiClient
{
    public Task<Result<Classification>> ClassifyComplaintAsync(string complaint, CancellationToken cancellationToken)
    {
        var category = complaint.Contains("payment", StringComparison.OrdinalIgnoreCase)
            ? ComplaintCategory.Payment
            : ComplaintCategory.Other;
        return Task.FromResult(new Result<Classification>(true,
            new Classification(category, 0.75), null));
    }
}
