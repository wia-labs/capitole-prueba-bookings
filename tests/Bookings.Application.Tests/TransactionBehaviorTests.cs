using Bookings.Application.Abstractions;
using Bookings.Application.Abstractions.BaseComandQuery;
using Bookings.Application.Behaviors;

namespace Bookings.Application.Tests;

public class TransactionBehaviorTests
{
    private sealed record Ping : ICommand<string>;

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public List<string> Calls { get; } = [];

        public Task BeginTransactionAsync(CancellationToken cancellationToken) => Record("begin");

        public Task CommitAsync(CancellationToken cancellationToken) => Record("commit");

        public Task RollbackAsync(CancellationToken cancellationToken) => Record("rollback");

        private Task Record(string call)
        {
            Calls.Add(call);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Handle_ConHandlerExitoso_AbreTransaccionYHaceUnSoloCommitDespuesDelHandler()
    {
        var unitOfWork = new FakeUnitOfWork();

        var response = await new TransactionBehavior<Ping, Result<string>>(unitOfWork).Handle(
            new Ping(),
            _ =>
            {
                unitOfWork.Calls.Add("handler");
                return Task.FromResult(Result.Success("ok"));
            },
            CancellationToken.None);

        Assert.Equal("ok", response.Value);
        Assert.Equal(["begin", "handler", "commit"], unitOfWork.Calls);
    }

    [Fact]
    public async Task Handle_ConHandlerQueFalla_HaceRollbackSinCommitYRelanzaLaExcepcion()
    {
        var unitOfWork = new FakeUnitOfWork();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new TransactionBehavior<Ping, Result<string>>(unitOfWork).Handle(
                new Ping(), _ => throw new InvalidOperationException(), CancellationToken.None));

        Assert.Equal(["begin", "rollback"], unitOfWork.Calls);
    }
}
