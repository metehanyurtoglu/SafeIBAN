using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SafeIban.Core;
using SafeIban.Functions;

namespace SafeIban.Tests;

public class IbanFunctionsTests
{
    private readonly IbanFunctions _functions = new();

    [Fact]
    public async Task Validates_an_iban_from_the_body()
    {
        var response = await _functions.Validate(Post("""{"iban": "TR330006100519786457841326"}"""));

        var result = Assert.IsType<IbanResult>(Assert.IsType<OkObjectResult>(response).Value);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    public async Task Rejects_an_unreadable_body(string body)
    {
        AssertBadRequest(await _functions.Validate(Post(body)));
    }

    [Fact]
    public async Task Batch_keeps_the_order_of_the_request()
    {
        var response = await _functions.ValidateBatch(Post("""{"ibans": ["TR00", "DE89370400440532013000", null]}"""));

        var results = Assert.IsType<List<IbanResult>>(Assert.IsType<OkObjectResult>(response).Value);
        Assert.Equal([false, true, false], results.Select(r => r.IsValid));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(IbanFunctions.MaxBatchSize + 1)]
    public async Task Batch_size_is_limited(int count)
    {
        var body = JsonSerializer.Serialize(new { ibans = Enumerable.Repeat("TR00", count) });

        AssertBadRequest(await _functions.ValidateBatch(Post(body)));
    }

    private static HttpRequest Post(string body)
    {
        var request = new DefaultHttpContext().Request;
        request.Method = HttpMethods.Post;
        request.ContentType = "application/json";
        request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        return request;
    }

    private static void AssertBadRequest(IActionResult response) =>
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ObjectResult>(response).StatusCode);
}
