using System.Linq.Expressions;
using Riok.Mapperly.Abstractions;

namespace Patterns.Mapping;

public class Product
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public decimal Price { get; init; }
    public decimal PurchasePrice { get; init; } // must never reach a customer
    public Maker? Maker { get; init; }
}

public record Maker(string Name, string Country);

public record ProductCard(int Id, string Name, decimal Price, string? MakerName);

public static class ProductMapping
{
    public static ProductCard ToCard(this Product product) =>
        new(product.Id, product.Name, product.Price, product.Maker?.Name);

    /// <summary>For queries: EF Core translates it, so only these columns are read.</summary>
    public static readonly Expression<Func<Product, ProductCard>> AsCard = product =>
        new ProductCard(product.Id, product.Name, product.Price, product.Maker != null ? product.Maker.Name : null);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ProductMapper
{
    public static partial ProductCard ToCard(Product product);
}

public class MappingTests
{
    private static readonly Product Tea = new()
    {
        Id = 7, Name = "Tea", Price = 4.5m, PurchasePrice = 1.2m, Maker = new("Leaf & Co", "IN"),
    };

    [Fact]
    public void All_three_ways_give_the_same_card()
    {
        var expected = new ProductCard(7, "Tea", 4.5m, "Leaf & Co");

        Assert.Equal(expected, Tea.ToCard());
        Assert.Equal(expected, new[] { Tea }.AsQueryable().Select(ProductMapping.AsCard).Single());
        Assert.Equal(expected, ProductMapper.ToCard(Tea));
    }
}
