using System.Text.Json;

using Microsoft.AspNetCore.Http;

using Serilog.Core;

using StudentsDistribution.Server.Exeptions;

namespace StudentsDistribution.Tests;

public class ExceptionMiddlewareTests
{
    private static async Task<(HttpContext Context, string Body)> Invoke(RequestDelegate next)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await new ExceptionMiddleware(Logger.None).InvokeAsync(context, next);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return (context, body);
    }

    [Fact]
    public async Task DistributionException_returns_400_with_camelCase_body()
    {
        var (context, body) = await Invoke(_ => throw new DistributionException("Room not found"));

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.StartsWith("application/json", context.Response.ContentType);
        var json = JsonDocument.Parse(body).RootElement;
        Assert.True(json.GetProperty("error").GetBoolean());
        Assert.Equal("Room not found", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Unexpected_exception_returns_500_with_generic_message()
    {
        var (context, body) = await Invoke(_ => throw new InvalidOperationException("secret details"));

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        var json = JsonDocument.Parse(body).RootElement;
        Assert.True(json.GetProperty("error").GetBoolean());
        Assert.DoesNotContain("secret", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task No_exception_leaves_response_untouched()
    {
        var (context, body) = await Invoke(_ => Task.CompletedTask);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Null(context.Response.ContentType);
        Assert.Empty(body);
    }
}
