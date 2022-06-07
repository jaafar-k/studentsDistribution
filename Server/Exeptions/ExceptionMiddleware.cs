using System.Text.Json;

using StudentsDistribution.Shared;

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
            MyResponse<string> response = new(string.Empty, string.Empty, true);

            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError("Error: " + ex.Message);

                if (ex is not DistributionException)
                {
                    _logger.LogError("Trace: " + ex.StackTrace);

                    if (ex.InnerException != null)
                    {
                        _logger.LogError("Inner Message" + ex.InnerException.Message);
                        _logger.LogError("Inner Stacktrace" + ex.InnerException.StackTrace);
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
