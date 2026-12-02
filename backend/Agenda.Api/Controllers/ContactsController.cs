using Agenda.Api.DTOs;
using Agenda.Api.CQRS;
using Microsoft.AspNetCore.Authorization;
using Agenda.Api.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class ContactsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ContactResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ContactResponse>>> GetAll(CancellationToken ct) => Ok(await dispatcher.SendAsync(new GetContactsQuery(), ct));

    [HttpGet("{id}")]
    public async Task<ActionResult<ContactResponse>> GetById(string id, CancellationToken ct)
    {
        var result = await dispatcher.SendAsync(new GetContactQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<ContactResponse>> Create(CreateContactRequest request, IValidator<CreateContactRequest> validator, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray())));
        try
        {
            var created = await dispatcher.SendAsync(new CreateContactCommand(request), ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (DuplicateEmailException ex) { return Conflict(new ProblemDetails { Title = "E-mail já cadastrado", Detail = ex.Message, Status = StatusCodes.Status409Conflict }); }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ContactResponse>> Update(string id, UpdateContactRequest request, IValidator<UpdateContactRequest> validator, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray())));
        try
        {
            var updated = await dispatcher.SendAsync(new UpdateContactCommand(id, request), ct);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (DuplicateEmailException ex) { return Conflict(new ProblemDetails { Title = "E-mail já cadastrado", Detail = ex.Message, Status = StatusCodes.Status409Conflict }); }
    }

    [HttpPatch("{id}")]
    public async Task<ActionResult<ContactResponse>> Patch(string id, PatchContactRequest request, IValidator<PatchContactRequest> validator, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray())));
        try
        {
            var updated = await dispatcher.SendAsync(new PatchContactCommand(id, request), ct);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (DuplicateEmailException ex) { return Conflict(new ProblemDetails { Title = "E-mail já cadastrado", Detail = ex.Message, Status = StatusCodes.Status409Conflict }); }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) => await dispatcher.SendAsync(new DeleteContactCommand(id), ct) ? NoContent() : NotFound();
}
