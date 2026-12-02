using MongoDB.Driver;

namespace Agenda.Api.Messaging;

public sealed class OutboxStore(IMongoClient client, IConfiguration configuration)
{
    private readonly IMongoCollection<OutboxMessage> messages = client
        .GetDatabase(configuration["MongoDb:Database"] ?? "agenda")
        .GetCollection<OutboxMessage>("outboxMessages");

    public async Task EnsureIndexesAsync(CancellationToken ct)
    {
        var index = new CreateIndexModel<OutboxMessage>(Builders<OutboxMessage>.IndexKeys
            .Ascending(x => x.PublishedAtUtc).Ascending(x => x.NextAttemptAtUtc).Ascending(x => x.OccurredAtUtc));
        await messages.Indexes.CreateOneAsync(index, cancellationToken: ct);
    }

    public Task<long> CountPendingAsync(CancellationToken ct) => messages.CountDocumentsAsync(x => x.PublishedAtUtc == null, cancellationToken: ct);

    public async Task<OutboxMessage?> ClaimNextAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var filter = Builders<OutboxMessage>.Filter.And(
            Builders<OutboxMessage>.Filter.Eq(x => x.PublishedAtUtc, null),
            Builders<OutboxMessage>.Filter.Lte(x => x.NextAttemptAtUtc, now),
            Builders<OutboxMessage>.Filter.Or(
                Builders<OutboxMessage>.Filter.Eq(x => x.LockedUntilUtc, null),
                Builders<OutboxMessage>.Filter.Lte(x => x.LockedUntilUtc, now)));
        var update = Builders<OutboxMessage>.Update
            .Set(x => x.LockedUntilUtc, now.AddSeconds(60))
            .Inc(x => x.Attempts, 1);
        return await messages.FindOneAndUpdateAsync(filter, update, new FindOneAndUpdateOptions<OutboxMessage>
        {
            Sort = Builders<OutboxMessage>.Sort.Ascending(x => x.OccurredAtUtc), ReturnDocument = ReturnDocument.After
        }, ct);
    }

    public Task MarkPublishedAsync(string id, CancellationToken ct) => messages.UpdateOneAsync(
        x => x.Id == id,
        Builders<OutboxMessage>.Update.Set(x => x.PublishedAtUtc, DateTime.UtcNow).Set(x => x.LockedUntilUtc, null).Set(x => x.LastError, null),
        cancellationToken: ct);

    public Task ScheduleRetryAsync(OutboxMessage message, Exception error, CancellationToken ct)
    {
        var delaySeconds = Math.Min(300, Math.Pow(2, Math.Min(message.Attempts, 8)));
        var detail = error.Message.Length <= 1000 ? error.Message : error.Message[..1000];
        return messages.UpdateOneAsync(x => x.Id == message.Id,
            Builders<OutboxMessage>.Update.Set(x => x.NextAttemptAtUtc, DateTime.UtcNow.AddSeconds(delaySeconds))
                .Set(x => x.LockedUntilUtc, null).Set(x => x.LastError, detail), cancellationToken: ct);
    }
}
