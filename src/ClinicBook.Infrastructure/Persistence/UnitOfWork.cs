using System.Text.Json;
using ClinicBook.Application.Common.Exceptions;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Infrastructure.Persistence;

/// <summary>
/// EF Core-backed unit of work.
/// </summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _dbContext;

    /// <summary>Initializes a new instance of the <see cref="UnitOfWork"/> class.</summary>
    /// <param name="dbContext">Application database context.</param>
    public UnitOfWork(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            WriteDomainEventsToOutbox();
            var result = await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException("The record was modified by another request.", ex);
        }
        catch (DbUpdateException ex)
        {
            throw new ConcurrencyConflictException("The operation conflicts with an existing record.", ex);
        }
    }

    private void WriteDomainEventsToOutbox()
    {
        var domainEntities = _dbContext.ChangeTracker
            .Entries<BaseEntity>()
            .Where(entry => entry.Entity.DomainEvents.Count > 0)
            .Select(entry => entry.Entity)
            .ToList();

        if (domainEntities.Count == 0)
        {
            return;
        }

        foreach (var entity in domainEntities)
        {
            foreach (var domainEvent in entity.DomainEvents)
            {
                var eventType = domainEvent.GetType();
                var eventTypeName = eventType.AssemblyQualifiedName ?? eventType.FullName;
                if (string.IsNullOrWhiteSpace(eventTypeName))
                {
                    continue;
                }

                var payload = JsonSerializer.Serialize((object)domainEvent, eventType, SerializerOptions);
                _dbContext.OutboxMessages.Add(
                    OutboxMessage.Create(eventTypeName, payload, domainEvent.OccurredOnUtc));
            }

            entity.ClearDomainEvents();
        }
    }
}
