namespace Agenda.Api.Messaging;

public sealed record ContactCreatedEvent(string ContactId, DateTime OccurredAtUtc);
public sealed record ContactUpdatedEvent(string ContactId, DateTime OccurredAtUtc);
public sealed record ContactDeletedEvent(string ContactId, DateTime OccurredAtUtc);
