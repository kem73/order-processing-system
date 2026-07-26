using OrderProcessing.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderProcessing.Infrastructure.Messaging.Consumers;

public sealed class AnalyticsConsumer(
    IConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<AnalyticsConsumer> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var channel = connection.CreateChannel();
            channel.ExchangeDeclare(MessageRouting.Exchange, ExchangeType.Topic, durable: true);
            channel.QueueDeclare("analytics", durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind("analytics", MessageRouting.Exchange, "#");

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.Received += async (_, ea) =>
                await IntegrationEventConsumerHelper.PersistAndAckAsync(scopeFactory, logger, channel, ea, "AnalyticsConsumer");

            channel.BasicConsume("analytics", autoAck: false, consumer);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Analytics consumer failed to start");
        }

        return Task.CompletedTask;
    }
}
