using System.Text.Json;
using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations.Schema;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Agenda.Api.Messaging;

[Table("outboxMessages")]
public sealed class OutboxMessage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [BsonElement("eventType")]
    public string EventType { get; set; } = string.Empty;
    [BsonElement("payload")]
    public string Payload { get; set; } = string.Empty;
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    [BsonElement("occurredAtUtc")]
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    [BsonElement("nextAttemptAtUtc")]
    public DateTime NextAttemptAtUtc { get; set; } = DateTime.UtcNow;
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    [BsonElement("publishedAtUtc")]
    public DateTime? PublishedAtUtc { get; set; }
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    [BsonElement("lockedUntilUtc")]
    public DateTime? LockedUntilUtc { get; set; }
    [BsonElement("attempts")]
    public int Attempts { get; set; }
    [BsonElement("lastError")]
    public string? LastError { get; set; }

    public static OutboxMessage Create<TEvent>(string eventType, TEvent data)
    {
        var message = new OutboxMessage { EventType = eventType, OccurredAtUtc = DateTime.UtcNow, NextAttemptAtUtc = DateTime.UtcNow };
        message.Payload = JsonSerializer.Serialize(new EventEnvelope<TEvent>(message.Id, eventType, message.OccurredAtUtc, data), JsonOptions);
        return message;
    }

    private sealed record EventEnvelope<T>(string EventId, string EventType, DateTime OccurredAtUtc, T Data);
}
