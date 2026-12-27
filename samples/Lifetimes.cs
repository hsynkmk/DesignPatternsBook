using Microsoft.Extensions.Hosting;

namespace Patterns.Lifetimes;

public sealed class Basket : IDisposable
{
    public bool IsDisposed { get; private set; }
    public void Dispose() => IsDisposed = true;
}

public class PriceCache(Basket basket) { public Basket Basket { get; } = basket; }

/// <summary>A hosted service is a singleton, so it opens a scope for each round of work.</summary>
public class BasketCleaner(IServiceScopeFactory scopes, TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await using var scope = scopes.CreateAsyncScope();
            var basket = scope.ServiceProvider.GetRequiredService<Basket>();
            // … work with it. It is disposed together with the scope.
        }
    }
}

public class LifetimeTests
{
    [Fact]
    public void Transient_scoped_and_singleton()
    {
        var services = new ServiceCollection();
        services.AddTransient<List<string>>(_ => []);
        services.AddScoped<Basket>();
        services.AddSingleton<Random>(_ => new Random());
        using var root = services.BuildServiceProvider();
        using var first = root.CreateScope();
        using var second = root.CreateScope();

        Assert.NotSame(first.Get<List<string>>(), first.Get<List<string>>());
        Assert.Same(first.Get<Basket>(), first.Get<Basket>());
        Assert.NotSame(first.Get<Basket>(), second.Get<Basket>());
        Assert.Same(first.Get<Random>(), second.Get<Random>());
    }

    [Fact]
    public void The_scope_disposes_what_it_created()
    {
        using var root = new ServiceCollection().AddScoped<Basket>().BuildServiceProvider();
        var scope = root.CreateScope();
        var basket = scope.Get<Basket>();

        scope.Dispose();

        Assert.True(basket.IsDisposed);
    }

    [Fact]
    public void Nobody_disposes_an_instance_that_you_created()
    {
        var mine = new Basket();
        var root = new ServiceCollection().AddSingleton(mine).BuildServiceProvider();

        root.Dispose();

        Assert.False(mine.IsDisposed);
    }

    [Fact]
    public void Validation_finds_a_captive_dependency()
    {
        var services = new ServiceCollection().AddScoped<Basket>().AddSingleton<PriceCache>();

        var error = Assert.Throws<AggregateException>(() => services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));

        Assert.Contains("Cannot consume scoped service", error.Message);
    }

    [Fact]
    public void Without_validation_the_basket_is_shared_by_everybody()
    {
        using var root = new ServiceCollection().AddScoped<Basket>().AddSingleton<PriceCache>().BuildServiceProvider();
        using var first = root.CreateScope();
        using var second = root.CreateScope();

        Assert.Same(first.Get<PriceCache>().Basket, second.Get<PriceCache>().Basket);
    }
}

file static class ScopeExtensions
{
    public static T Get<T>(this IServiceScope scope) where T : notnull => scope.ServiceProvider.GetRequiredService<T>();
}
