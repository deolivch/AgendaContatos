using Agenda.Api.DTOs;
using Agenda.Api.Services;

namespace Agenda.Api.CQRS;

public sealed class GetContactsHandler(IContactReadService service) : IRequestHandler<GetContactsQuery, IReadOnlyList<ContactResponse>>
{
    public Task<IReadOnlyList<ContactResponse>> HandleAsync(GetContactsQuery request, CancellationToken ct) => service.GetAllAsync(ct);
}
public sealed class GetContactHandler(IContactReadService service) : IRequestHandler<GetContactQuery, ContactResponse?>
{
    public Task<ContactResponse?> HandleAsync(GetContactQuery request, CancellationToken ct) => service.GetByIdAsync(request.Id, ct);
}
public sealed class CreateContactHandler(IContactWriteService service) : IRequestHandler<CreateContactCommand, ContactResponse>
{
    public async Task<ContactResponse> HandleAsync(CreateContactCommand request, CancellationToken ct)
    {
        return await service.CreateAsync(request.Request, ct);
    }
}
public sealed class UpdateContactHandler(IContactWriteService service) : IRequestHandler<UpdateContactCommand, ContactResponse?>
{
    public async Task<ContactResponse?> HandleAsync(UpdateContactCommand request, CancellationToken ct)
    {
        return await service.UpdateAsync(request.Id, request.Request, ct);
    }
}
public sealed class PatchContactHandler(IContactWriteService service) : IRequestHandler<PatchContactCommand, ContactResponse?>
{
    public async Task<ContactResponse?> HandleAsync(PatchContactCommand request, CancellationToken ct)
    {
        return await service.PatchAsync(request.Id, request.Request, ct);
    }
}
public sealed class DeleteContactHandler(IContactWriteService service) : IRequestHandler<DeleteContactCommand, bool>
{
    public async Task<bool> HandleAsync(DeleteContactCommand request, CancellationToken ct)
    {
        return await service.DeleteAsync(request.Id, ct);
    }
}
