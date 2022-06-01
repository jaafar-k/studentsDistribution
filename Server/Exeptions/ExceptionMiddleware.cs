using System.Text.Json;

using StudentsDistribution.Server.Models;

namespace StudentsDistribution.Server.Exeptions
{
    internal class ExceptionMiddleware : IMiddleware
    {
        private readonly ILogger<ExceptionMiddleware> _logger;
        public ExceptionMiddleware(ILogger<ExceptionMiddleware> logger)
        {
            _logger = logger;
        }
        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            Response<string> response = new("", "", true);

            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);

                if (ex is not DistributionException)
                {
                    _logger.LogError("Error: " + ex.StackTrace);

                    if (ex.InnerException != null)
                    {
                        _logger.LogError("Inner Message" + ex.InnerException.Message);
                        _logger.LogError("Inner Stacktrace" + ex.InnerException.StackTrace);
                    }

                    response = Response.Error<string>("An error occured.");
                }
                else if (ex is DistributionException)
                {
                    response = Response.Error<string>(ex.Message);
                }
                var json = JsonSerializer.Serialize(response);
                await context.Response.WriteAsync(json);
            }
        }
    }
}
