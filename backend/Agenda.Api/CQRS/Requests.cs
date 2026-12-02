using Agenda.Api.DTOs;

namespace Agenda.Api.CQRS;

public interface IRequest<TResponse> { }
public interface IRequestHandler<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
public interface IDispatcher
{
    Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken);
}

public sealed class Dispatcher(IServiceProvider services) : IDispatcher
{
    public Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)
    {
        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        dynamic handler = services.GetRequiredService(handlerType);
        return handler.HandleAsync((dynamic)request, cancellationToken);
    }
}

public sealed record GetContactsQuery() : IRequest<IReadOnlyList<ContactResponse>>;
public sealed record GetContactQuery(string Id) : IRequest<ContactResponse?>;
public sealed record CreateContactCommand(CreateContactRequest Request) : IRequest<ContactResponse>;
public sealed record UpdateContactCommand(string Id, UpdateContactRequest Request) : IRequest<ContactResponse?>;
public sealed record PatchContactCommand(string Id, PatchContactRequest Request) : IRequest<ContactResponse?>;
public sealed record DeleteContactCommand(string Id) : IRequest<bool>;
