using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.TestHost;

namespace Patterns.Endpoints;

public interface IEndpoint
{
    static abstract void Map(IEndpointRouteBuilder routes);
}

/// <summary>Everything about one request in one place.</summary>
public sealed class AddReview : IEndpoint
{
    public record Request([Range(1, 5)] int Stars, [Required, StringLength(500)] string Text);
    public record Response(int Id, int Stars);

    public static void Map(IEndpointRouteBuilder routes) => routes
        .MapPost("/products/{productId:int}/reviews", Handle)
        .WithName("AddReview")
        .WithTags("Reviews");

    private static Results<Created<Response>, NotFound> Handle(int productId, Request request, ReviewStore reviews)
    {
        if (!reviews.HasProduct(productId)) return TypedResults.NotFound();

        var id = reviews.Add(productId, request.Stars, request.Text);
        return TypedResults.Created($"/products/{productId}/reviews/{id}", new Response(id, request.Stars));
    }
}

public class ReviewStore
{
    private readonly List<(int ProductId, int Stars, string Text)> _reviews = [];
    public bool HasProduct(int id) => id == 1;
    public int Add(int productId, int stars, string text) { _reviews.Add((productId, stars, text)); return _reviews.Count; }
}

public static class EndpointExtensions
{
    public static IEndpointRouteBuilder Map<TEndpoint>(this IEndpointRouteBuilder routes) where TEndpoint : IEndpoint
    {
        TEndpoint.Map(routes);
        return routes;
    }
}

public class EndpointTests
{
    private static async Task<HttpClient> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<ReviewStore>();
        builder.Services.AddValidation();

        var app = builder.Build();
        app.Map<AddReview>();
        await app.StartAsync(TestContext.Current.CancellationToken);
        return app.GetTestClient();
    }

    [Theory]
    [InlineData(1, 5, HttpStatusCode.Created)]
    [InlineData(1, 6, HttpStatusCode.BadRequest)]
    [InlineData(2, 5, HttpStatusCode.NotFound)]
    public async Task Each_answer_has_its_status(int product, int stars, HttpStatusCode expected)
    {
        var client = await StartAsync();

        var response = await client.PostAsJsonAsync($"/products/{product}/reviews",
            new AddReview.Request(stars, "Nice."), TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }
}
