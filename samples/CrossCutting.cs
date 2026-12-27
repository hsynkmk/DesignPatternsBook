using System.Diagnostics;

namespace Patterns.CrossCutting;

public interface ICommandHandler<in TCommand>
{
    Task HandleAsync(TCommand command, CancellationToken ct);
}

public record ChangePrice(int ProductId, decimal NewPrice);

/// <summary>Only the business step. No logging, no permissions, no retries.</summary>
public class ChangePriceHandler(Prices prices) : ICommandHandler<ChangePrice>
{
    public Task HandleAsync(ChangePrice command, CancellationToken ct)
    {
        prices[command.ProductId] = command.NewPrice;
        return Task.CompletedTask;
    }
}

public class Prices : Dictionary<int, decimal>;

/// <summary>Works for every command, because it knows nothing about them.</summary>
public class Timed<TCommand>(ICommandHandler<TCommand> inner, ILogger<Timed<TCommand>> log) : ICommandHandler<TCommand>
{
    public async Task HandleAsync(TCommand command, CancellationToken ct)
    {
        var start = Stopwatch.GetTimestamp();
        try
        {
            await inner.HandleAsync(command, ct);
        }
        finally
        {
            log.LogInformation("{Command} took {Elapsed}", typeof(TCommand).Name, Stopwatch.GetElapsedTime(start));
        }
    }
}

public record CurrentUser(string Name, bool IsManager);

public class ManagersOnly<TCommand>(ICommandHandler<TCommand> inner, CurrentUser user) : ICommandHandler<TCommand>
{
    public Task HandleAsync(TCommand command, CancellationToken ct) =>
        user.IsManager
            ? inner.HandleAsync(command, ct)
            : throw new UnauthorizedAccessException($"{user.Name} may not run {typeof(TCommand).Name}.");
}

public class CrossCuttingTests
{
    private static ServiceProvider Build(CurrentUser user)
    {
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<Prices>();
        services.AddSingleton(user);

        services.AddScoped<ICommandHandler<ChangePrice>, ChangePriceHandler>();
        services.Decorate(typeof(ICommandHandler<>), typeof(ManagersOnly<>));
        services.Decorate(typeof(ICommandHandler<>), typeof(Timed<>)); // the last one is the outermost

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task A_manager_changes_the_price()
    {
        using var scope = Build(new CurrentUser("ada", IsManager: true)).CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ChangePrice>>();

        await handler.HandleAsync(new ChangePrice(1, 9.99m), TestContext.Current.CancellationToken);

        Assert.IsType<Timed<ChangePrice>>(handler);
        Assert.Equal(9.99m, scope.ServiceProvider.GetRequiredService<Prices>()[1]);
    }

    [Fact]
    public async Task Others_may_not()
    {
        using var scope = Build(new CurrentUser("bob", IsManager: false)).CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ChangePrice>>();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.HandleAsync(new ChangePrice(1, 9.99m), TestContext.Current.CancellationToken));

        Assert.Empty(scope.ServiceProvider.GetRequiredService<Prices>());
    }
}
