namespace Application.Interfaces;

public interface IExecutionStrategyTransactionService
{
    Task ExecuteAsync(Func<Task> operation, CancellationToken cancellationToken = default);
}
