using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;
using Bookings.Application.Behaviors;
using FluentValidation;

namespace Bookings.Application.Tests;

public class ValidationBehaviorTests
{
    private sealed record Ping(string Name) : ICommand<string>;

    private sealed class PingValidator : AbstractValidator<Ping>
    {
        public PingValidator() =>
            RuleFor(x => x.Name).NotEmpty().WithMessage("obligatorio").OverridePropertyName("name");
    }

    [Fact]
    public async Task Handle_ConErrores_LanzaExcepcionConErroresPorCampoYNoLlamaAlSiguiente()
    {
        var behavior = new ValidationBehavior<Ping, Result<string>>([new PingValidator()]);
        var called = false;

        var ex = await Assert.ThrowsAsync<Exceptions.ValidationException>(() =>
            behavior.Handle(new Ping(""), _ => { called = true; return Task.FromResult(Result.Success("ok")); }, CancellationToken.None));

        Assert.False(called);
        var error = Assert.Single(ex.Errors);
        Assert.Equal(new Exceptions.ValidationError("name", "obligatorio"), error);
    }

    [Fact]
    public async Task Handle_SinErrores_ContinuaElPipeline()
    {
        var behavior = new ValidationBehavior<Ping, Result<string>>([new PingValidator()]);

        var response = await behavior.Handle(new Ping("x"), _ => Task.FromResult(Result.Success("ok")), CancellationToken.None);

        Assert.Equal("ok", response.Value);
    }

    [Fact]
    public async Task Handle_SinValidadoresRegistrados_ContinuaElPipeline()
    {
        var behavior = new ValidationBehavior<Ping, Result<string>>([]);

        var response = await behavior.Handle(new Ping(""), _ => Task.FromResult(Result.Success("ok")), CancellationToken.None);

        Assert.Equal("ok", response.Value);
    }
}
