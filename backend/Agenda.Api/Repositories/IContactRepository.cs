using Agenda.Api.Domain;
using Agenda.Api.Messaging;

namespace Agenda.Api.Repositories;

public interface IContactLookupRepository
{
    Task<Contact?> GetByIdAsync(string id, CancellationToken cancellationToken);
}

public interface IContactReadRepository : IContactLookupRepository
{
    Task<IReadOnlyList<Contact>> GetAllAsync(CancellationToken cancellationToken);
}

public interface IContactWriteRepository : IContactLookupRepository
{
    Task<bool> EmailExistsAsync(string normalizedEmail, string? excludingId, CancellationToken cancellationToken);
    Task AddAsync(Contact contact, CancellationToken cancellationToken);
    Task UpdateAsync(Contact contact, CancellationToken cancellationToken);
    Task DeleteAsync(Contact contact, CancellationToken cancellationToken);
    Task AddWithOutboxAsync(Contact contact, OutboxMessage message, CancellationToken cancellationToken);
    Task UpdateWithOutboxAsync(Contact contact, OutboxMessage message, CancellationToken cancellationToken);
    Task DeleteWithOutboxAsync(Contact contact, OutboxMessage message, CancellationToken cancellationToken);
}

// Composite contract retained for callers that need both read and write operations.
public interface IContactRepository : IContactReadRepository, IContactWriteRepository { }
