using Bookings.Application.Abstractions.Messaging;

namespace Bookings.Application.Abstractions.BaseComandQuery;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>
{

}