using Agenda.Api.Domain;
using Agenda.Api.DTOs;
using Agenda.Api.Messaging;
using Agenda.Api.Repositories;
using Agenda.Api.Services;
using Agenda.Api.Validators;
using Moq;
using Xunit;

namespace Agenda.Tests;

public sealed class ContactServiceTests
{
    private readonly Mock<IContactWriteRepository> repository = new();
    private ContactWriteService CreateService() => new(repository.Object);

    [Fact]
    public async Task CreateValidator_RejectsMissingNameAndMalformedEmailAndPhone()
    {
        var result = await new CreateContactValidator().ValidateAsync(new CreateContactRequest("", "not-an-email", "12"));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "Name");
        Assert.Contains(result.Errors, error => error.PropertyName == "Email");
        Assert.Contains(result.Errors, error => error.PropertyName == "Phone");
    }

    [Fact]
    public async Task Create_NormalizesFieldsAndPersistsContactAndOutboxMessage()
    {
        repository.Setup(r => r.EmailExistsAsync("ana@example.com", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var result = await CreateService().CreateAsync(new("  Ana Silva ", " ANA@EXAMPLE.COM ", " (11) 99999-0000 "), CancellationToken.None);

        Assert.Equal("Ana Silva", result.Name);
        Assert.Equal("ana@example.com", result.Email);
        Assert.Equal("(11) 99999-0000", result.Phone);
        repository.Verify(r => r.AddWithOutboxAsync(It.Is<Contact>(c => c.Email == "ana@example.com"), It.Is<OutboxMessage>(m => m.EventType == "contacts.created"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_RejectsDuplicateEmail()
    {
        repository.Setup(r => r.EmailExistsAsync("ana@example.com", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        await Assert.ThrowsAsync<DuplicateEmailException>(() => CreateService().CreateAsync(new("Ana", "ana@example.com", "11999990000"), CancellationToken.None));
        repository.Verify(r => r.AddWithOutboxAsync(It.IsAny<Contact>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetById_ReturnsNullForInvalidObjectId()
    {
        var result = await new ContactReadService(Mock.Of<IContactReadRepository>()).GetByIdAsync("invalid", CancellationToken.None);
        Assert.Null(result);
    }

    [Fact]
    public async Task Delete_ReturnsFalseWhenContactDoesNotExist()
    {
        var id = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
        repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((Contact?)null);
        Assert.False(await CreateService().DeleteAsync(id, CancellationToken.None));
        repository.Verify(r => r.DeleteWithOutboxAsync(It.IsAny<Contact>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Patch_UpdatesOnlyProvidedFieldsAndNormalizesThem()
    {
        var id = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
        var contact = new Contact { Id = id, Name = "Ana", Email = "ana@example.com", Phone = "11999990000" };
        repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(contact);
        repository.Setup(r => r.EmailExistsAsync("novo@example.com", id, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateService().PatchAsync(id, new(null, " NOVO@EXAMPLE.COM ", " (11) 98888-0000 "), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Ana", result.Name);
        Assert.Equal("novo@example.com", result.Email);
        Assert.Equal("(11) 98888-0000", result.Phone);
        repository.Verify(r => r.UpdateWithOutboxAsync(contact, It.Is<OutboxMessage>(m => m.EventType == "contacts.updated"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Patch_RejectsDuplicateEmailWithoutUpdating()
    {
        var id = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
        var contact = new Contact { Id = id, Name = "Ana", Email = "ana@example.com", Phone = "11999990000" };
        repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(contact);
        repository.Setup(r => r.EmailExistsAsync("ocupado@example.com", id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<DuplicateEmailException>(() => CreateService().PatchAsync(id, new(null, "ocupado@example.com", null), CancellationToken.None));

        repository.Verify(r => r.UpdateWithOutboxAsync(It.IsAny<Contact>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Patch_ReturnsNullForInvalidObjectId()
    {
        var result = await CreateService().PatchAsync("invalid", new("Novo nome", null, null), CancellationToken.None);

        Assert.Null(result);
        repository.Verify(r => r.GetByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(r => r.UpdateWithOutboxAsync(It.IsAny<Contact>(), It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PatchValidator_AllowsOmittedFieldsAndRejectsEmptyProvidedFields()
    {
        var validator = new PatchContactValidator();

        Assert.True((await validator.ValidateAsync(new PatchContactRequest(null, null, null))).IsValid);
        var result = await validator.ValidateAsync(new PatchContactRequest("", null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "Name");
    }
}
