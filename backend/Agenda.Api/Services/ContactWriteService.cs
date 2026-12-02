using Agenda.Api.Domain;
using Agenda.Api.DTOs;
using Agenda.Api.Repositories;
using Agenda.Api.Messaging;

namespace Agenda.Api.Services;

public interface IContactWriteService
{
    Task<ContactResponse> CreateAsync(CreateContactRequest request, CancellationToken ct);
    Task<ContactResponse?> UpdateAsync(string id, UpdateContactRequest request, CancellationToken ct);
    Task<ContactResponse?> PatchAsync(string id, PatchContactRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(string id, CancellationToken ct);
}

public sealed class ContactWriteService(IContactWriteRepository repository) : IContactWriteService
{
    public async Task<ContactResponse> CreateAsync(CreateContactRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await repository.EmailExistsAsync(email, null, ct)) throw new DuplicateEmailException(email);
        var now = DateTime.UtcNow;
        var contact = new Contact { Name = request.Name.Trim(), Email = email, Phone = request.Phone.Trim(), CreatedAtUtc = now, UpdatedAtUtc = now };
        await repository.AddWithOutboxAsync(contact, OutboxMessage.Create("contacts.created", new ContactCreatedEvent(contact.Id, now)), ct);
        return ContactMap.ToResponse(contact);
    }

    public async Task<ContactResponse?> UpdateAsync(string id, UpdateContactRequest request, CancellationToken ct)
    {
        if (!MongoDB.Bson.ObjectId.TryParse(id, out _)) return null;
        var contact = await repository.GetByIdAsync(id, ct);
        if (contact is null) return null;
        var email = request.Email.Trim().ToLowerInvariant();
        if (await repository.EmailExistsAsync(email, id, ct)) throw new DuplicateEmailException(email);
        contact.Name = request.Name.Trim(); contact.Email = email; contact.Phone = request.Phone.Trim(); contact.UpdatedAtUtc = DateTime.UtcNow;
        await repository.UpdateWithOutboxAsync(contact, OutboxMessage.Create("contacts.updated", new ContactUpdatedEvent(contact.Id, contact.UpdatedAtUtc)), ct);
        return ContactMap.ToResponse(contact);
    }

    public async Task<ContactResponse?> PatchAsync(string id, PatchContactRequest request, CancellationToken ct)
    {
        if (!MongoDB.Bson.ObjectId.TryParse(id, out _)) return null;
        var contact = await repository.GetByIdAsync(id, ct);
        if (contact is null) return null;
        if (request.Email is not null)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            if (await repository.EmailExistsAsync(email, id, ct)) throw new DuplicateEmailException(email);
            contact.Email = email;
        }
        if (request.Name is not null) contact.Name = request.Name.Trim();
        if (request.Phone is not null) contact.Phone = request.Phone.Trim();
        contact.UpdatedAtUtc = DateTime.UtcNow;
        await repository.UpdateWithOutboxAsync(contact, OutboxMessage.Create("contacts.updated", new ContactUpdatedEvent(contact.Id, contact.UpdatedAtUtc)), ct);
        return ContactMap.ToResponse(contact);
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct)
    {
        if (!MongoDB.Bson.ObjectId.TryParse(id, out _)) return false;
        var contact = await repository.GetByIdAsync(id, ct);
        if (contact is null) return false;
        await repository.DeleteWithOutboxAsync(contact, OutboxMessage.Create("contacts.deleted", new ContactDeletedEvent(contact.Id, DateTime.UtcNow)), ct);
        return true;
    }
}
