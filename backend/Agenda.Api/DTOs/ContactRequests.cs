namespace Agenda.Api.DTOs;

public sealed record CreateContactRequest(string Name, string Email, string Phone);
public sealed record UpdateContactRequest(string Name, string Email, string Phone);
public sealed record PatchContactRequest(string? Name, string? Email, string? Phone);
public sealed record ContactResponse(string Id, string Name, string Email, string Phone, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
