using System.Text.Json;

using ILogger = Serilog.ILogger;

using StudentsDistribution.Server.Resources;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Exeptions
{
    internal class ExceptionMiddleware : IMiddleware
    {
        private readonly ILogger _logger;
        public ExceptionMiddleware(ILogger logger)
        {
            _logger = logger;
        }
        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            MyResponse<string> response = new(string.Empty, string.Empty, true);

            try
            {
                await next(context);
                _logger.Information("Handled {Method}", next.Method.Name);
            }
            catch (Exception ex)
            {
                _logger.Error("Error: {Message}", ex.Message);

                if (ex is not DistributionException)
                {
                    _logger.Error("Trace: {StackTrace}", ex.StackTrace);

                    if (ex.InnerException != null)
                    {
                        _logger.Error("Inner Message: {Message}", ex.InnerException.Message);
                        _logger.Error("Inner Stacktrace: {StackTrace}", ex.InnerException.StackTrace);
                    }

                    response = MyResponse.Error<string>(Messages.Get("UnexpectedError"));
                }
                else
                {
                    response = MyResponse.Error<string>(ex.Message);
                }

                if (context.Response.HasStarted)
                {
                    _logger.Warning("Response already started, cannot write error response");
                    return;
                }

                context.Response.StatusCode = ex is DistributionException
                    ? StatusCodes.Status400BadRequest
                    : StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/json; charset=utf-8";
                var json = JsonSerializer.Serialize(response, JsonSerializerOptions.Web);
                await context.Response.WriteAsync(json);
            }
        }
    }
}
