using Agenda.Api.DTOs;
using FluentValidation;

namespace Agenda.Api.Validators;

public abstract class ContactRequestValidator<T> : AbstractValidator<T> where T : class
{
    protected void ConfigureRules(
        System.Linq.Expressions.Expression<Func<T, string>> name,
        System.Linq.Expressions.Expression<Func<T, string>> email,
        System.Linq.Expressions.Expression<Func<T, string>> phone)
    {
        RuleFor(name).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(100);
        RuleFor(email).NotEmpty().WithMessage("E-mail é obrigatório.").EmailAddress().MaximumLength(254);
        RuleFor(phone).NotEmpty().WithMessage("Telefone é obrigatório.").Matches(@"^[0-9+() .-]{8,20}$").WithMessage("Informe um telefone válido (8 a 20 caracteres).");
    }
}

public sealed class CreateContactValidator : ContactRequestValidator<CreateContactRequest>
{
    public CreateContactValidator() => ConfigureRules(x => x.Name, x => x.Email, x => x.Phone);
}

public sealed class UpdateContactValidator : ContactRequestValidator<UpdateContactRequest>
{
    public UpdateContactValidator() => ConfigureRules(x => x.Name, x => x.Email, x => x.Phone);
}

public sealed class PatchContactValidator : AbstractValidator<PatchContactRequest>
{
    public PatchContactValidator()
    {
        When(x => x.Name is not null, () =>
            RuleFor(x => x.Name).NotEmpty().WithMessage("Nome não pode ser vazio.").MaximumLength(100));
        When(x => x.Email is not null, () =>
            RuleFor(x => x.Email).NotEmpty().WithMessage("E-mail não pode ser vazio.").EmailAddress().MaximumLength(254));
        When(x => x.Phone is not null, () =>
            RuleFor(x => x.Phone).NotEmpty().WithMessage("Telefone não pode ser vazio.").Matches(@"^[0-9+() .-]{8,20}$").WithMessage("Informe um telefone válido (8 a 20 caracteres)."));
    }
}
