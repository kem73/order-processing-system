namespace OrderProcessing.Application.Common.Interfaces.Services;

public interface IMessagePublisher
{
    Task PublishAsync(string exchange, string routingKey, object message, CancellationToken cancellationToken = default);
}
