using Microsoft.Extensions.Http.Resilience;
using Polly;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("ExternalApi", client =>
    {
        client.BaseAddress = new Uri("http://localhost:5057/");
    })
    .AddResilienceHandler("RetryPolicy", pipeline =>
    {
        pipeline.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = false
        });
    });

var app = builder.Build();

app.MapGet("/test-retry", async (IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("ExternalApi");

    var response = await client.GetAsync("unstable");

    response.EnsureSuccessStatusCode();

    return await response.Content.ReadFromJsonAsync<object>();
});

var attempts = 0;
app.MapGet("/unstable", () =>
{
    attempts++;

    Console.WriteLine($"Server received request #{attempts}");

    if (attempts <= 2)
    {
        return Results.StatusCode(503);
    }

    return Results.Ok(new
    {
        Message = "Request succeeded!",
        Attempts = attempts
    });
});
app.Run();
