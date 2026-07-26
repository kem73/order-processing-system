using OrderProcessing.Application.Common.Interfaces.Services;

namespace OrderProcessing.Infrastructure.Identity;

public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
