using Core;
using Core.Interfaces;
using Core.Services;
using Core.Validators;
using Functions.Middleware;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.OpenApi.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication(workerApp => 
    {
        workerApp.UseMiddleware<ExceptionHandlingMiddleware>();
    })
    .ConfigureServices(services =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        services.AddSingleton<IIbanValidator, IbanValidator>();
        services.AddSingleton<IIbanService, IbanService>();
    })
    .ConfigureOpenApi()
    .Build();

host.Run();
