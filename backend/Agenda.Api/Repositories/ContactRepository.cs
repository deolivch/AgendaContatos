using Agenda.Api.Data;
using Agenda.Api.Domain;
using Agenda.Api.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Repositories;

public sealed class ContactRepository(AgendaDbContext db) : IContactRepository
{
    public async Task<IReadOnlyList<Contact>> GetAllAsync(CancellationToken ct) =>
        await db.Contacts.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    public Task<Contact?> GetByIdAsync(string id, CancellationToken ct) =>
        db.Contacts.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, string? excludingId, CancellationToken ct) =>
        db.Contacts.AnyAsync(c => c.Email == email && (excludingId == null || c.Id != excludingId), ct);

    public async Task AddAsync(Contact contact, CancellationToken ct)
    {
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Contact contact, CancellationToken ct) => await db.SaveChangesAsync(ct);

    public async Task DeleteAsync(Contact contact, CancellationToken ct)
    {
        db.Contacts.Remove(contact);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddWithOutboxAsync(Contact contact, OutboxMessage message, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Contacts.Add(contact);
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task UpdateWithOutboxAsync(Contact contact, OutboxMessage message, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task DeleteWithOutboxAsync(Contact contact, OutboxMessage message, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Contacts.Remove(contact);
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
