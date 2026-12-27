var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

int connectionAttempts = 0;

app.MapGet("/inventory/{productId:int}", async (int productId, ILogger<Program> logger) =>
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
    catch (HttpRequestException ex)
    {
        logger.LogError(ex, "Inventory service failed for product {ProductId}", productId);

        return Results.Problem(
            title: "Inventory service is unavailable.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Unexpected error for product {ProductId}", productId);

        return Results.Problem(
            title: "An unexpected error occurred.",
            statusCode: StatusCodes.Status500InternalServerError);
    }
});
/*app.MapGet("/inventory/{productId}", async (int productId) =>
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
    catch (Exception ex)
    {
        return Results.Problem(
            title: ex.Message,
            statusCode: ex.Message);
    }
});*/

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
        throw new BadHttpRequestException("Some error");
    
    return 50;
}