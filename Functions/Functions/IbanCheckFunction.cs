using Core;
using Core.Models;
using Functions.DTos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Attributes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using System.Net;
using System.Text.Json;

namespace Functions.Functions
{
    /// <summary>
    /// HTTP Entry points for IBAN validation, batch processing, and transfer verification.
    /// </summary>
    public class IbanCheckFunction
    {
        private readonly ILogger<IbanCheckFunction> _logger;
        private readonly IIbanService _ibanService;
        private readonly IConfiguration _config;

        public IbanCheckFunction(ILogger<IbanCheckFunction> logger, IIbanService ibanService, IConfiguration config)
        {
            _logger = logger;
            _ibanService = ibanService;
            _config = config;
        }

        /// <summary>
        /// Validates a single TR IBAN provided via Query String or JSON Body.
        /// </summary>
        [Function("validate")]
        [OpenApiOperation(operationId: "validate", tags: new[] { "IBAN" }, Summary = "Validate TR IBAN", Description = "Checks format, checksum and resolves bank info.")]
        [OpenApiParameter(name: "iban", In = ParameterLocation.Query, Required = false, Type = typeof(string), Description = "The TR IBAN to validate.")]
        [OpenApiRequestBody("application/json", typeof(object), Description = "JSON body containing { \"iban\": \"TR...\" }")]
        [OpenApiResponseWithBody(statusCode: HttpStatusCode.OK, contentType: "application/json", bodyType: typeof(IbanValidationResult), Description = "The validation result")]
        [OpenApiResponseWithBody(statusCode: HttpStatusCode.BadRequest, contentType: "application/json", bodyType: typeof(object), Description = "Invalid input")]
        public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequest req)
        {
            _logger.LogInformation("Processing single IBAN validation request.");

            // 1. Attempt to extract IBAN from query parameters
            string? iban = req.Query["iban"];

            // 2. If query is empty, attempt to read from JSON body
            if (string.IsNullOrWhiteSpace(iban))
            {
                using var reader = new StreamReader(req.Body);
                string requestBody = await reader.ReadToEndAsync();

                if (!string.IsNullOrEmpty(requestBody))
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var data = JsonSerializer.Deserialize<JsonElement>(requestBody);

                    if (data.TryGetProperty("iban", out var ibanProp))
                    {
                        iban = ibanProp.GetString();
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(iban))
            {
                _logger.LogWarning("IBAN validation request received without a valid input.");

                return new BadRequestObjectResult(new
                {
                    Error = "Please provide an IBAN via query string (?iban=TR...) or in the request body ({\"iban\": \"TR...\"})."
                });
            }

            var result = _ibanService.Validate(iban);

            return new OkObjectResult(result);
        }

        /// <summary>
        /// Validates a list of IBANs (Bulk processing). Max 100 items allowed.
        /// </summary>
        [Function("validateBatch")]
        [OpenApiOperation(operationId: "validateBatch", tags: new[] { "IBAN" }, Summary = "Bulk IBAN Validation")]
        [OpenApiRequestBody("application/json", typeof(List<string>), Description = "Array of IBAN strings")]
        [OpenApiResponseWithBody(statusCode: HttpStatusCode.OK, contentType: "application/json", bodyType: typeof(List<IbanValidationResult>))]
        public async Task<IActionResult> RunBatch([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
        {
            _logger.LogInformation("Processing batch IBAN validation request.");

            using var reader = new StreamReader(req.Body);
            string requestBody = await reader.ReadToEndAsync();
            var ibans = JsonSerializer.Deserialize<List<string>>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (ibans == null || ibans.Count == 0)
            {
                _logger.LogWarning("Batch request received with an empty list.");

                return new BadRequestObjectResult(new { Error = "Please provide a non-empty list of IBANs." });
            }

            int maxBatchSize = _config.GetValue<int>("MaxBatchSize", 100);

            if (ibans.Count > maxBatchSize)
            {
                _logger.LogWarning("Batch size limit exceeded. Requested: {Count}, MaxAllowed: {MaxAllowed}", ibans.Count, maxBatchSize);

                return new BadRequestObjectResult(new { Error = $"Batch size cannot exceed {maxBatchSize} items." });
            }

            var results = _ibanService.ValidateBatch(ibans);

            return new OkObjectResult(results);
        }

        /// <summary>
        /// Validates transfer compatibility between two TR IBANs.
        /// </summary>
        [Function("validateTransfer")]
        [OpenApiOperation(operationId: "validateTransfer", tags: new[] { "Transfer" }, Summary = "Validate Pre-Transfer")]
        [OpenApiRequestBody("application/json", typeof(TransferRequest), Description = "Source and Destination IBANs")]
        [OpenApiResponseWithBody(statusCode: HttpStatusCode.OK, contentType: "application/json", bodyType: typeof(TransferValidationResult))]
        public async Task<IActionResult> RunTransfer([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
        {
            _logger.LogInformation("Processing pre-transfer validation request.");

            using var reader = new StreamReader(req.Body);
            string requestBody = await reader.ReadToEndAsync();
            var data = JsonSerializer.Deserialize<TransferRequest>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (data == null || string.IsNullOrEmpty(data.SourceIban) || string.IsNullOrEmpty(data.DestinationIban))
            {
                _logger.LogWarning("Transfer validation requested with missing IBAN parameters.");

                return new BadRequestObjectResult(new { Error = "SourceIban and DestinationIban are required." });
            }

            var result = _ibanService.ValidateTransfer(data.SourceIban, data.DestinationIban);

            return new OkObjectResult(result);
        }
    }
}
