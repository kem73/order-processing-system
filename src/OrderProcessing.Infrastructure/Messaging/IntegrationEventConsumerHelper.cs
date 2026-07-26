using System.Text;
using OrderProcessing.Application.Common.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderProcessing.Infrastructure.Messaging;

internal static class IntegrationEventConsumerHelper
{
    internal static async Task PersistAndAckAsync(
        IServiceScopeFactory scopeFactory,
        ILogger logger,
        IModel channel,
        BasicDeliverEventArgs ea,
        string consumerName)
    {
        var body = Encoding.UTF8.GetString(ea.Body.ToArray());
        var eventType = ea.BasicProperties?.Type ?? ea.RoutingKey;

        try
        {
            using var scope = scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IIntegrationEventLogRepository>();
            await repository.AddAsync(consumerName, ea.RoutingKey, eventType, body);
            channel.BasicAck(ea.DeliveryTag, false);
            logger.LogInformation("{Consumer} persisted event {RoutingKey}", consumerName, ea.RoutingKey);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Consumer} failed to persist event {RoutingKey}", consumerName, ea.RoutingKey);
            channel.BasicNack(ea.DeliveryTag, false, requeue: true);
        }
    }
}
