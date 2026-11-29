using Bookings.Application.Abstractions;
using Bookings.Application.Behaviors;
using FluentValidation;
using MediatR;

namespace Bookings.Application.Tests;

public class ValidationBehaviorTests
{
    private sealed record Ping(string Name) : IRequest<string>;

    private sealed class PingValidator : AbstractValidator<Ping>
    {
        public PingValidator() =>
            RuleFor(x => x.Name).NotEmpty().WithMessage("obligatorio").OverridePropertyName("name");
    }

    [Fact]
    public async Task Handle_ConErrores_LanzaExcepcionConErroresPorCampoYNoLlamaAlSiguiente()
    {
        var behavior = new ValidationBehavior<Ping, string>([new PingValidator()]);
        var called = false;

        var ex = await Assert.ThrowsAsync<RequestValidationException>(() =>
            behavior.Handle(new Ping(""), _ => { called = true; return Task.FromResult("ok"); }, CancellationToken.None));

        Assert.False(called);
        Assert.Equal(["obligatorio"], ex.Errors["name"]);
    }

    [Fact]
    public async Task Handle_SinErrores_ContinuaElPipeline()
    {
        var behavior = new ValidationBehavior<Ping, string>([new PingValidator()]);

        var response = await behavior.Handle(new Ping("x"), _ => Task.FromResult("ok"), CancellationToken.None);

        Assert.Equal("ok", response);
    }

    [Fact]
    public async Task Handle_SinValidadoresRegistrados_ContinuaElPipeline()
    {
        var behavior = new ValidationBehavior<Ping, string>([]);

        Assert.Equal("ok", await behavior.Handle(new Ping(""), _ => Task.FromResult("ok"), CancellationToken.None));
    }
}
