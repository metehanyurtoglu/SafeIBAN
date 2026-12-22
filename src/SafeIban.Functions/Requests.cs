using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace SafeIban.Functions;

public sealed record ValidateRequest(string? Iban);

public sealed record BatchRequest(IReadOnlyList<string?>? Ibans);

public sealed record TransferRequest(string? Source, string? Destination);

internal static class RequestReader
{
    /// <summary>Returns null when the body is missing or is not valid JSON.</summary>
    public static async Task<T?> ReadBodyAsync<T>(this HttpRequest request) where T : class
    {
        if (!request.HasJsonContentType())
        {
            return null;
        }

        try
        {
            return await request.ReadFromJsonAsync<T>(request.HttpContext.RequestAborted);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
