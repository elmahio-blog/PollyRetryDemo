using System.Net;
using Microsoft.Extensions.Http.Resilience;
using Polly;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddHttpClient("Inventory", client =>
    {
        client.BaseAddress =
            new Uri("http://localhost:5213/");
    })
    .AddResilienceHandler("InventoryRetry", pipeline =>
    {
        pipeline.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = false,
            ShouldHandle = args =>
                ValueTask.FromResult(
                    args.Outcome.Exception is HttpRequestException ||
                    args.Outcome.Result?.StatusCode == HttpStatusCode.RequestTimeout ||
                    args.Outcome.Result?.StatusCode == HttpStatusCode.TooManyRequests ||
                    args.Outcome.Result?.StatusCode == HttpStatusCode.BadRequest ||
                    args.Outcome.Exception is HttpRequestException ||
                    (int?)args.Outcome.Result?.StatusCode >= 500
                )
            /*ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>()
                .Handle<TimeoutException>()
                .HandleResult(res=>
                        res.StatusCode == HttpStatusCode.RequestTimeout 
                        || res.StatusCode ==  HttpStatusCode.ServiceUnavailable
                        || res.StatusCode == HttpStatusCode.GatewayTimeout
                        || res.StatusCode == HttpStatusCode.BadRequest
                    )*/
        });
    });

var app = builder.Build();

app.MapPost("/orders/{productId}", async (
    int productId,
    IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("Inventory");

    var response = await client.GetAsync(
        $"inventory/{productId}");

    response.EnsureSuccessStatusCode();

    var inventory = await response.Content
        .ReadFromJsonAsync<object>();

    return Results.Ok(new
    {
        Message = "Order can be processed.",
        Inventory = inventory
    });
});

app.Run();