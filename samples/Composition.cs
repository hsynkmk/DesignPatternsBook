namespace Patterns.Composition;

public record Order(int Id, string Customer, decimal Total);

public interface IOrders { Task AddAsync(Order order, CancellationToken ct); }
public interface IPayments { Task ChargeAsync(string customer, decimal amount, CancellationToken ct); }

/// <summary>Something that has to happen after an order was placed.</summary>
public interface IOrderPlacedHandler
{
    Task HandleAsync(Order order, CancellationToken ct);
}

public class PlaceOrder(IOrders orders, IPayments payments, IEnumerable<IOrderPlacedHandler> handlers)
{
    public async Task HandleAsync(Order order, CancellationToken ct)
    {
        await payments.ChargeAsync(order.Customer, order.Total, ct);
        await orders.AddAsync(order, ct);
        foreach (var handler in handlers) await handler.HandleAsync(order, ct);
    }
}

public class SendConfirmation(ILogger<SendConfirmation> log) : IOrderPlacedHandler
{
    public Task HandleAsync(Order order, CancellationToken ct)
    {
        log.LogInformation("Confirmation for order {Id}", order.Id);
        return Task.CompletedTask;
    }
}

public class LoyaltyPoints : IOrderPlacedHandler
{
    private readonly Dictionary<string, int> _points = [];
    public int Of(string customer) => _points.GetValueOrDefault(customer);

    public Task HandleAsync(Order order, CancellationToken ct)
    {
        _points[order.Customer] = Of(order.Customer) + (int)order.Total;
        return Task.CompletedTask;
    }
}

public class MemoryOrders : IOrders
{
    public List<Order> All { get; } = [];
    public Task AddAsync(Order order, CancellationToken ct) { All.Add(order); return Task.CompletedTask; }
}

public class TestPayments : IPayments
{
    public Task ChargeAsync(string customer, decimal amount, CancellationToken ct) => Task.CompletedTask;
}

/// <summary>Everything the checkout needs, registered in one place that belongs to the checkout.</summary>
public static class CheckoutRegistration
{
    public static IServiceCollection AddCheckout(this IServiceCollection services)
    {
        services.AddSingleton<IOrders, MemoryOrders>();
        services.AddSingleton<IPayments, TestPayments>();
        services.AddSingleton<LoyaltyPoints>();
        services.AddSingleton<IOrderPlacedHandler>(provider => provider.GetRequiredService<LoyaltyPoints>());
        services.AddSingleton<IOrderPlacedHandler, SendConfirmation>();
        services.AddScoped<PlaceOrder>();
        return services;
    }
}

public class CompositionTests
{
    [Fact]
    public async Task The_container_builds_the_whole_graph()
    {
        var provider = new ServiceCollection().AddLogging().AddCheckout()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<PlaceOrder>()
            .HandleAsync(new Order(1, "ada", 25.50m), TestContext.Current.CancellationToken);

        Assert.Equal(25, provider.GetRequiredService<LoyaltyPoints>().Of("ada"));
    }

    [Fact]
    public async Task The_same_graph_works_without_a_container()
    {
        var points = new LoyaltyPoints();
        var placeOrder = new PlaceOrder(new MemoryOrders(), new TestPayments(), [points]);

        await placeOrder.HandleAsync(new Order(1, "ada", 10m), TestContext.Current.CancellationToken);

        Assert.Equal(10, points.Of("ada"));
    }
}
