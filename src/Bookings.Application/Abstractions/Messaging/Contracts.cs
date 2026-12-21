namespace Bookings.Application.Abstractions.Messaging;

/// <summary>Mensaje (command o query) que produce una respuesta de tipo <typeparamref name="TResponse"/>.</summary>
public interface IRequest<out TResponse>
{
}

/// <summary>Caso de uso: exactamente un handler por tipo de request.</summary>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}

/// <summary>Invoca al siguiente eslabón del pipeline (otro behavior o, al final, el handler).</summary>
public delegate Task<TResponse> RequestHandlerDelegate<TResponse>(CancellationToken cancellationToken = default);

/// <summary>Preocupación transversal que envuelve la ejecución del handler.</summary>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : notnull
{
    Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
}

/// <summary>Punto de entrada para ejecutar commands y queries.</summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}
