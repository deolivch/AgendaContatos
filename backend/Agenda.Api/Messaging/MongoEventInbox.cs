using System.ComponentModel.DataAnnotations.Schema;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace Agenda.Api.Messaging;

[Table("processedEvents")]
public sealed class ProcessedEvent
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public string Id { get; set; } = string.Empty;
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    [BsonElement("processedAtUtc")]
    public DateTime ProcessedAtUtc { get; set; }
}

/// <summary>
/// Consumer helper. The callback must perform its MongoDB writes with the supplied session
/// and the same MongoClient so the inbox marker and business effect commit together.
/// </summary>
public sealed class MongoEventInbox(IMongoClient client, IConfiguration configuration)
{
    private readonly IMongoCollection<ProcessedEvent> processed = client
        .GetDatabase(configuration["MongoDb:Database"] ?? "agenda")
        .GetCollection<ProcessedEvent>("processedEvents");

    public async Task<bool> ExecuteOnceAsync(string eventId, Func<IClientSessionHandle, CancellationToken, Task> process, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(eventId)) throw new ArgumentException("Event id is required.", nameof(eventId));
        using var session = await client.StartSessionAsync(cancellationToken: ct);
        session.StartTransaction();
        try
        {
            await processed.InsertOneAsync(session, new ProcessedEvent { Id = eventId, ProcessedAtUtc = DateTime.UtcNow }, cancellationToken: ct);
        }
        catch (Exception ex) when (IsDuplicateKey(ex))
        {
            try { await session.AbortTransactionAsync(ct); } catch { }
            return false;
        }

        try
        {
            await process(session, ct);
            await session.CommitTransactionAsync(ct);
            return true;
        }
        catch
        {
            try { await session.AbortTransactionAsync(ct); } catch { }
            throw;
        }
    }

    private static bool IsDuplicateKey(Exception ex) =>
        ex is MongoWriteException write && write.WriteError.Code == 11000 ||
        ex is MongoCommandException command && command.Code == 11000;
}
