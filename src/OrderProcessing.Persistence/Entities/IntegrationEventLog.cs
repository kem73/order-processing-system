namespace OrderProcessing.Persistence.Entities;

public sealed class IntegrationEventLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ConsumerName { get; set; } = string.Empty;
    public string RoutingKey { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}
