using Bookings.Application.Abstractions;
using Bookings.Application.Exceptions;
using Bookings.Application.Messaging;
using Bookings.Domain;
using Bookings.Domain.Common;
using Bookings.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Infrastructure.Persistence;

public sealed class BookingsDbContext(DbContextOptions<BookingsDbContext> options, IServiceProvider services) : DbContext(options), IUnitOfWork
{
    private IDbContextTransaction? _transaction;

    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BookingsDbContext).Assembly);

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entities = ChangeTracker.Entries<Entity>().Select(entry => entry.Entity).ToList();
        var events = entities.SelectMany(entity => entity.GetDomainEvents()).ToList();
        var handler = services.GetRequiredService<BookingDomainEventHandler>();
        foreach (var domainEvent in events)
        {
            handler.Handle(domainEvent);
        }

        try
        {
            var result = await base.SaveChangesAsync(cancellationToken);
            foreach (var entity in entities)
            {
                entity.ClearDomainEvents();
            }
            return result;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException("La excepcion por concurrencia se disparo", ex);
        }
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken) =>
        _transaction ??= await Database.BeginTransactionAsync(cancellationToken);

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        if (_transaction is null)
        {
            throw new InvalidOperationException("No hay una transacción activa.");
        }

        await SaveChangesAsync(cancellationToken);
        await _transaction.CommitAsync(cancellationToken);
        await DisposeTransactionAsync();
    }

    public async Task RollbackAsync(CancellationToken cancellationToken)
    {
        if (_transaction is null)
        {
            return;
        }

        try
        {
            await _transaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await DisposeTransactionAsync();
        }
    }

    private async Task DisposeTransactionAsync()
    {
        await _transaction!.DisposeAsync();
        _transaction = null;
    }
}
