namespace Agenda.Api.Services;

public sealed class DuplicateEmailException(string email)
    : Exception($"Já existe um contato com o e-mail '{email}'.");
