using RabbitMQ.Client;

namespace OrderProcessing.Infrastructure.Messaging;

public sealed class RabbitMqConnectionFactory
{
    public static IConnection CreateConnection(RabbitMqSettings settings)
    {
        var factory = new ConnectionFactory
        {
            HostName = settings.Host,
            Port = settings.Port,
            UserName = settings.Username,
            Password = settings.Password,
            DispatchConsumersAsync = true
        };
        return factory.CreateConnection();
    }
}
