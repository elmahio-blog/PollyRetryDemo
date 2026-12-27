var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

int connectionAttempts = 0;

app.MapGet("/inventory/{productId:int}", async (
    int productId,
    ILogger<Program> logger) =>
{
    try
    {
        var quantity = await GetInventoryAsync(productId);

        return Results.Ok(new
        {
            ProductId = productId,
            AvailableQuantity = quantity
        });
    }
    catch (TimeoutException ex)
    {
        logger.LogWarning(ex,
            "Temporary database timeout for product {ProductId}",
            productId);

        return Results.Problem(
            title: "Inventory database temporarily unavailable.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception ex)
    {
        logger.LogError(ex,
            "Unexpected inventory error for product {ProductId}",
            productId);

        return Results.Problem(
            title: "An unexpected error occurred.",
            statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.Run();

async Task<int> GetInventoryAsync(int productId)
{
    connectionAttempts++;

    Console.WriteLine(
        $"Database connection attempt: {connectionAttempts}");

    await Task.Delay(100);

    if (connectionAttempts <= 1)
    {
        throw new TimeoutException(
            "Temporary database connection timeout.");
    }

    if (connectionAttempts == 2)
    {
        throw new InvalidOperationException(
            "Unexpected inventory processing error.");
    }

    return 50;
}