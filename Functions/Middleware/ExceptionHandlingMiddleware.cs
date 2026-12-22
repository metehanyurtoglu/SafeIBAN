using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;

namespace Functions.Middleware
{
    public class ExceptionHandlingMiddleware : IFunctionsWorkerMiddleware
    {
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(ILogger<ExceptionHandlingMiddleware> logger)
        {
            _logger = logger;
        }

        public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
        {
            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unhandled exception occurred during function execution.");

                var req = await context.GetHttpRequestDataAsync();
                
                if (req != null)
                {
                    var res = req.CreateResponse(HttpStatusCode.BadRequest);
                    res.Headers.Add("Content-Type", "application/json");

                    var errorResponse = new
                    {
                        Error = "An error occurred processing the request.",
                        Details = ex is JsonException ? "Invalid JSON format." : "Internal Server Error"
                    };

                    await res.WriteStringAsync(JsonSerializer.Serialize(errorResponse));
                    
                    context.GetInvocationResult().Value = res;
                }
            }
        }
    }
}
