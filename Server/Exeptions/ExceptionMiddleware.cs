using System.Text.Json;

using ILogger = Serilog.ILogger;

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
                _logger.Information("Handled " + next.Method.Name);
            }
            catch (Exception ex)
            {
                _logger.Error("Error: " + ex.Message);

                if (ex is not DistributionException)
                {
                    _logger.Error("Trace: " + ex.StackTrace);

                    if (ex.InnerException != null)
                    {
                        _logger.Error("Inner Message" + ex.InnerException.Message);
                        _logger.Error("Inner Stacktrace" + ex.InnerException.StackTrace);
                    }

                    response = MyResponse.Error<string>("An error occured. Reload the page.");
                }
                else if (ex is DistributionException)
                {
                    response = MyResponse.Error<string>(ex.Message);
                }
                var json = JsonSerializer.Serialize(response);
                await context.Response.WriteAsync(json);
            }
        }
    }
}
