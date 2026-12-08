using Bookings.Application.Abstractions.Messaging;
namespace Bookings.Application.Abstractions.BaseComandQuery;

public interface IQueryHandler<TQuery, TResponse>
: IRequestHandler<TQuery, Result<TResponse>>
where TQuery : IQuery<TResponse>
{

}