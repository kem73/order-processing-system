using OrderProcessing.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderProcessing.Infrastructure.Messaging.Consumers;

public sealed class AuditConsumer(
    IConnection connection,
    IServiceScopeFactory scopeFactory,
    ILogger<AuditConsumer> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var channel = connection.CreateChannel();
            channel.ExchangeDeclare(MessageRouting.Exchange, ExchangeType.Topic, durable: true);
            channel.QueueDeclare("audit", durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind("audit", MessageRouting.Exchange, "#");

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.Received += async (_, ea) =>
                await IntegrationEventConsumerHelper.PersistAndAckAsync(scopeFactory, logger, channel, ea, "AuditConsumer");

            channel.BasicConsume("audit", autoAck: false, consumer);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Audit consumer failed to start");
        }

        return Task.CompletedTask;
    }
}
