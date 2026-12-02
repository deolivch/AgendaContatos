using Agenda.Api.Domain;
using Agenda.Api.DTOs;
using Agenda.Api.Repositories;

namespace Agenda.Api.Services;

public interface IContactReadService
{
    Task<IReadOnlyList<ContactResponse>> GetAllAsync(CancellationToken ct);
    Task<ContactResponse?> GetByIdAsync(string id, CancellationToken ct);
}

public sealed class ContactReadService(IContactReadRepository repository) : IContactReadService
{
    public async Task<IReadOnlyList<ContactResponse>> GetAllAsync(CancellationToken ct) =>
        (await repository.GetAllAsync(ct)).Select(ContactMap.ToResponse).ToList();

    public async Task<ContactResponse?> GetByIdAsync(string id, CancellationToken ct)
    {
        if (!MongoDB.Bson.ObjectId.TryParse(id, out _)) return null;
        var contact = await repository.GetByIdAsync(id, ct);
        return contact is null ? null : ContactMap.ToResponse(contact);
    }
}

internal static class ContactMap
{
    public static ContactResponse ToResponse(Contact c) => new(c.Id, c.Name, c.Email, c.Phone, c.CreatedAtUtc, c.UpdatedAtUtc);
}
