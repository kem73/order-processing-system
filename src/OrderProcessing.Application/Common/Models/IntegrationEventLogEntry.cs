namespace OrderProcessing.Application.Common.Models;

public sealed record IntegrationEventLogEntry(
    Guid Id,
    string ConsumerName,
    string RoutingKey,
    string EventType,
    string Payload,
    DateTime ProcessedAt);
