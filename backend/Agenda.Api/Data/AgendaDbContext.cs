using Agenda.Api.Domain;
using Agenda.Api.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Data;

public sealed class AgendaDbContext(DbContextOptions<AgendaDbContext> options) : DbContext(options)
{
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Contact>().HasKey(c => c.Id);
        modelBuilder.Entity<Contact>().Property(c => c.Name).IsRequired();
        modelBuilder.Entity<Contact>().Property(c => c.Email).IsRequired();
        modelBuilder.Entity<Contact>().Property(c => c.Phone).IsRequired();
        modelBuilder.Entity<OutboxMessage>().HasKey(m => m.Id);
        modelBuilder.Entity<OutboxMessage>().Property(m => m.EventType).IsRequired();
        modelBuilder.Entity<OutboxMessage>().Property(m => m.Payload).IsRequired();
    }
}
