using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using SafeIban.Core;

namespace SafeIban.Functions;

// IBANs are personal data: they are only accepted in the body, never in the URL, and are not logged.
public class IbanFunctions
{
    public const int MaxBatchSize = 100;

    [Function("ValidateIban")]
    public async Task<IActionResult> Validate(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "v1/ibans/validate")] HttpRequest request)
    {
        var body = await request.ReadBodyAsync<ValidateRequest>();

        return body is null
            ? BadRequest("Send a JSON body such as {\"iban\": \"TR...\"}.")
            : new OkObjectResult(IbanValidator.Validate(body.Iban));
    }

    [Function("ValidateIbans")]
    public async Task<IActionResult> ValidateBatch(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "v1/ibans/validate-batch")] HttpRequest request)
    {
        var body = await request.ReadBodyAsync<BatchRequest>();

        if (body?.Ibans is not { Count: > 0 and <= MaxBatchSize } ibans)
        {
            return BadRequest($"Send a JSON body with 1 to {MaxBatchSize} items in \"ibans\".");
        }

        return new OkObjectResult(ibans.Select(IbanValidator.Validate).ToList());
    }

    [Function("CheckTransfer")]
    public async Task<IActionResult> CheckTransfer(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "v1/transfers/check")] HttpRequest request)
    {
        var body = await request.ReadBodyAsync<TransferRequest>();

        return body is null
            ? BadRequest("Send a JSON body with \"source\" and \"destination\".")
            : new OkObjectResult(TransferCheck.Create(body.Source, body.Destination));
    }

    [Function("ListBanks")]
    public IActionResult ListBanks(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "v1/banks")] HttpRequest request) =>
        new OkObjectResult(BankDirectory.All);

    [Function("Health")]
    public IActionResult Health(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health")] HttpRequest request) =>
        new OkObjectResult(new { status = "ok" });

    private static ObjectResult BadRequest(string detail) =>
        new(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Invalid request", Detail = detail })
        {
            StatusCode = StatusCodes.Status400BadRequest
        };
}
