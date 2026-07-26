using System.Text;
using System.Text.Json;
using OrderProcessing.Application.Common.Interfaces.Services;
using RabbitMQ.Client;

namespace OrderProcessing.Infrastructure.Messaging;

public sealed class RabbitMqMessagePublisher(IConnection connection) : IMessagePublisher
{
    public Task PublishAsync(string exchange, string routingKey, object message, CancellationToken cancellationToken = default)
    {
        using var channel = connection.CreateChannel();
        channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.MessageId = Guid.NewGuid().ToString();
        properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        channel.BasicPublish(exchange, routingKey, properties, body);
        return Task.CompletedTask;
    }
}
