using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;
using Bookings.Application.Abstractions.Messaging;

namespace Bookings.Application.Behaviors;

/// <summary>
/// Único punto de transacción y commit de los commands: los handlers solo modifican el agregado y este behavior
/// persiste todo (agregado y mensajes de la Outbox) en una sola transacción. Si algo falla se hace rollback.
/// </summary>
public sealed class TransactionBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseCommand
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var response = await next(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
            return response;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
