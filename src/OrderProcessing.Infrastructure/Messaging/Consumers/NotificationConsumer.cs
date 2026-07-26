using OrderProcessing.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderProcessing.Infrastructure.Messaging.Consumers;

public sealed class NotificationConsumer(
    IConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<NotificationConsumer> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var channel = connection.CreateChannel();
            channel.ExchangeDeclare(MessageRouting.Exchange, ExchangeType.Topic, durable: true);
            channel.QueueDeclare("notifications", durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind("notifications", MessageRouting.Exchange, "orders.*");
            channel.QueueBind("notifications", MessageRouting.Exchange, "payments.*");

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.Received += async (_, ea) =>
                await IntegrationEventConsumerHelper.PersistAndAckAsync(scopeFactory, logger, channel, ea, "NotificationConsumer");

            channel.BasicConsume("notifications", autoAck: false, consumer);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "RabbitMQ notification consumer failed to start");
        }

        return Task.CompletedTask;
    }
}
