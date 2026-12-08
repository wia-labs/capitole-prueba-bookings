using System.Collections.Concurrent;
using Bookings.Application.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Application.Messaging;

/// <summary>
/// Resuelve el handler del request y lo ejecuta dentro del pipeline de behaviors.
/// Los behaviors se aplican en el orden en que se registraron: el primero es el más externo.
/// </summary>
internal sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    private static readonly ConcurrentDictionary<Type, Type> InvokerTypes = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var invokerType = InvokerTypes.GetOrAdd(
            request.GetType(),
            requestType => typeof(RequestInvoker<,>).MakeGenericType(requestType, typeof(TResponse)));

        var invoker = (RequestInvoker<TResponse>)Activator.CreateInstance(invokerType)!;
        return invoker.Invoke(request, serviceProvider, cancellationToken);
    }

    private abstract class RequestInvoker<TResponse>
    {
        public abstract Task<TResponse> Invoke(
            IRequest<TResponse> request,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken);
    }

    private sealed class RequestInvoker<TRequest, TResponse> : RequestInvoker<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public override Task<TResponse> Invoke(
            IRequest<TResponse> request,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken)
        {
            var handler = serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>();
            var behaviors = serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>();
            var typedRequest = (TRequest)request;

            RequestHandlerDelegate<TResponse> pipeline = ct => handler.Handle(typedRequest, ct);

            foreach (var behavior in behaviors.Reverse())
            {
                var next = pipeline;
                pipeline = ct => behavior.Handle(typedRequest, next, ct);
            }

            return pipeline(cancellationToken);
        }
    }
}
