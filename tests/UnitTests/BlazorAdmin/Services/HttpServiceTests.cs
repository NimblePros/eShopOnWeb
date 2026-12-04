using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BlazorAdmin.Services;
using BlazorShared;
using BlazorShared.Models;
using Microsoft.Extensions.Options;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Services;

public class HttpServiceTests
{
    private const string FastEndpointsValidationError =
        """{"statusCode":400,"message":"One or more errors occurred!","errors":{"generalErrors":["Username 'bad name' is invalid, can only contain letters or digits."]}}""";

    [Fact]
    public async Task HttpPostShowsFirstValidationErrorInsteadOfGenericMessage()
    {
        var (service, toasts) = CreateService(HttpStatusCode.BadRequest, FastEndpointsValidationError);

        var result = await service.HttpPost<object>("users", new { });

        Assert.Null(result);
        Assert.Equal(("Username 'bad name' is invalid, can only contain letters or digits.", ToastLevel.Error), Assert.Single(toasts.Shown));
    }

    [Fact]
    public async Task HttpPutShowsFirstValidationError()
    {
        var (service, toasts) = CreateService(HttpStatusCode.BadRequest, FastEndpointsValidationError);

        var result = await service.HttpPut<object>("users", new { });

        Assert.Null(result);
        Assert.Equal("Username 'bad name' is invalid, can only contain letters or digits.", Assert.Single(toasts.Shown).Message);
    }

    [Fact]
    public async Task HttpPutWithoutResultShowsFirstValidationError()
    {
        var (service, toasts) = CreateService(HttpStatusCode.BadRequest, FastEndpointsValidationError);

        var status = await service.HttpPut("users/1/roles", new { });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("Username 'bad name' is invalid, can only contain letters or digits.", Assert.Single(toasts.Shown).Message);
    }

    [Fact]
    public async Task HttpPostShowsMessageGivenExceptionMiddlewareError()
    {
        // ExceptionMiddleware serializes ErrorDetails with PascalCase names and no errors.
        var (service, toasts) = CreateService(HttpStatusCode.Conflict, """{"StatusCode":409,"Message":"User already exists.","TraceId":"abc"}""");

        await service.HttpPost<object>("users", new { });

        Assert.Equal("User already exists.", Assert.Single(toasts.Shown).Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    public async Task HttpPutShowsStatusCodeGivenNoErrorMessageInBody(string body)
    {
        var (service, toasts) = CreateService(HttpStatusCode.NotFound, body);

        var result = await service.HttpPut<object>("users", new { });

        Assert.Null(result);
        Assert.Equal("The request failed (404).", Assert.Single(toasts.Shown).Message);
    }

    [Fact]
    public async Task HttpDeleteShowsMessageGivenError()
    {
        var (service, toasts) = CreateService(HttpStatusCode.BadRequest, """{"statusCode":400,"message":"The default admin user cannot be deleted."}""");

        await service.HttpDelete("users/1");

        Assert.Equal("The default admin user cannot be deleted.", Assert.Single(toasts.Shown).Message);
    }

    private const string CatalogItemJson = """{"id":7,"name":"Mug","catalogBrandId":2,"catalogTypeId":1,"price":4.5}""";

    [Fact]
    public async Task HttpGetReturnsDeserializedResultGivenSuccess()
    {
        var (service, handler, toasts) = CreateRecordingService(HttpStatusCode.OK, CatalogItemJson);

        var result = await service.HttpGet<CatalogItem>("catalog-items/7");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/catalog-items/7", request.Uri);
        Assert.NotNull(result);
        Assert.Equal(7, result.Id);
        Assert.Equal("Mug", result.Name);
        Assert.Equal(4.5m, result.Price);
        Assert.Empty(toasts.Shown);
    }

    [Fact]
    public async Task HttpGetReturnsNullWithoutToastGivenFailure()
    {
        var (service, _, toasts) = CreateRecordingService(HttpStatusCode.NotFound, CatalogItemJson);

        var result = await service.HttpGet<CatalogItem>("catalog-items/7");

        Assert.Null(result);
        Assert.Empty(toasts.Shown);
    }

    [Fact]
    public async Task HttpDeleteByIdReturnsDeserializedResultGivenSuccess()
    {
        var (service, handler, toasts) = CreateRecordingService(HttpStatusCode.OK, CatalogItemJson);

        var result = await service.HttpDelete<CatalogItem>("catalog-items", 7);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("https://api.test/catalog-items/7", request.Uri);
        Assert.NotNull(result);
        Assert.Equal(7, result.Id);
        Assert.Empty(toasts.Shown);
    }

    [Fact]
    public async Task HttpDeleteByIdReturnsNullWithoutToastGivenFailure()
    {
        var (service, _, toasts) = CreateRecordingService(HttpStatusCode.NotFound, CatalogItemJson);

        var result = await service.HttpDelete<CatalogItem>("catalog-items", 7);

        Assert.Null(result);
        Assert.Empty(toasts.Shown);
    }

    [Theory]
    [InlineData("7")]
    [InlineData(null)]
    public async Task HttpDeleteReturnsDeserializedResultAndShowsSuccessToastGivenSuccess(string? id)
    {
        var (service, handler, toasts) = CreateRecordingService(HttpStatusCode.OK, CatalogItemJson);

        var result = id is null
            ? await service.HttpDelete<CatalogItem>("catalog-items/7")
            : await service.HttpDelete<CatalogItem>("catalog-items", id);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("https://api.test/catalog-items/7", request.Uri);
        Assert.NotNull(result);
        Assert.Equal(7, result.Id);
        Assert.Equal(("Deleted successfully!", ToastLevel.Success), Assert.Single(toasts.Shown));
    }

    [Theory]
    [InlineData("7")]
    [InlineData(null)]
    public async Task HttpDeleteReturnsNullAndShowsErrorToastGivenFailure(string? id)
    {
        var (service, _, toasts) = CreateRecordingService(HttpStatusCode.BadRequest, """{"statusCode":400,"message":"The item is still ordered."}""");

        var result = id is null
            ? await service.HttpDelete<CatalogItem>("catalog-items/7")
            : await service.HttpDelete<CatalogItem>("catalog-items", id);

        Assert.Null(result);
        Assert.Equal(("The item is still ordered.", ToastLevel.Error), Assert.Single(toasts.Shown));
    }

    [Fact]
    public async Task HttpDeleteReturnsStatusAndShowsSuccessToastGivenSuccess()
    {
        var (service, handler, toasts) = CreateRecordingService(HttpStatusCode.NoContent, "");

        var status = await service.HttpDelete("catalog-items/7");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("https://api.test/catalog-items/7", request.Uri);
        Assert.Equal(HttpStatusCode.NoContent, status);
        Assert.Equal(("Deleted successfully!", ToastLevel.Success), Assert.Single(toasts.Shown));
    }

    [Fact]
    public async Task HttpPostSendsJsonAndReturnsCreatedResultGivenSuccess()
    {
        var (service, handler, toasts) = CreateRecordingService(HttpStatusCode.Created, $$"""{"catalogItem":{{CatalogItemJson}}}""");

        var result = await service.HttpPost<CreateCatalogItemResponse>("catalog-items", new CreateCatalogItemRequest { Name = "Mug", CatalogBrandId = 2 });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.test/catalog-items", request.Uri);
        Assert.Equal("application/json", request.MediaType);
        Assert.NotNull(request.Body);
        using var sent = JsonDocument.Parse(request.Body);
        Assert.Equal("Mug", sent.RootElement.GetProperty("Name").GetString());
        Assert.Equal(2, sent.RootElement.GetProperty("CatalogBrandId").GetInt32());
        Assert.NotNull(result);
        Assert.Equal(7, result.CatalogItem.Id);
        Assert.Equal(("Created successfully!", ToastLevel.Success), Assert.Single(toasts.Shown));
    }

    [Fact]
    public async Task HttpPutSendsJsonAndReturnsUpdatedResultGivenSuccess()
    {
        var (service, handler, toasts) = CreateRecordingService(HttpStatusCode.OK, $$"""{"catalogItem":{{CatalogItemJson}}}""");

        var result = await service.HttpPut<EditCatalogItemResult>("catalog-items", new CatalogItem { Id = 7, Name = "Mug" });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("https://api.test/catalog-items", request.Uri);
        Assert.Equal("application/json", request.MediaType);
        Assert.NotNull(request.Body);
        using var sent = JsonDocument.Parse(request.Body);
        Assert.Equal(7, sent.RootElement.GetProperty("Id").GetInt32());
        Assert.NotNull(result);
        Assert.Equal("Mug", result.CatalogItem.Name);
        Assert.Equal(("Updated successfully!", ToastLevel.Success), Assert.Single(toasts.Shown));
    }

    [Fact]
    public async Task HttpPutWithoutResultReturnsStatusAndShowsSuccessToastGivenSuccess()
    {
        var (service, handler, toasts) = CreateRecordingService(HttpStatusCode.OK, "");

        var status = await service.HttpPut("users/1/roles", new { Role = "Administrators" });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("https://api.test/users/1/roles", request.Uri);
        Assert.NotNull(request.Body);
        using var sent = JsonDocument.Parse(request.Body);
        Assert.Equal("Administrators", sent.RootElement.GetProperty("Role").GetString());
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(("Updated successfully!", ToastLevel.Success), Assert.Single(toasts.Shown));
    }

    [Theory]
    [InlineData("""{"errors":{"name":"Not a list."},"message":"Fallback."}""", "Fallback.")]
    [InlineData("""{"errors":{"name":[],"description":[1,"  "],"price":["Price is too high."]}}""", "Price is too high.")]
    [InlineData("""{"errors":["Not an object."],"message":"Fallback."}""", "Fallback.")]
    [InlineData("""{"message":42}""", "The request failed (400).")]
    [InlineData("""{"message":"  "}""", "The request failed (400).")]
    [InlineData("""{"statusCode":400}""", "The request failed (400).")]
    public async Task HttpPostShowsFirstUsableErrorMessageGivenErrorBody(string body, string expected)
    {
        var (service, _, toasts) = CreateRecordingService(HttpStatusCode.BadRequest, body);

        var result = await service.HttpPost<object>("users", new { });

        Assert.Null(result);
        Assert.Equal((expected, ToastLevel.Error), Assert.Single(toasts.Shown));
    }

    private static (HttpService Service, RecordingHandler Handler, ToastRecorder Toasts) CreateRecordingService(HttpStatusCode statusCode, string body)
    {
        var handler = new RecordingHandler(statusCode, body);
        var options = Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" });
        var toastService = new ToastService();
        return (new HttpService(new HttpClient(handler), options, toastService), handler, new ToastRecorder(toastService));
    }

    private sealed record SentRequest(HttpMethod Method, string? Uri, string? MediaType, string? Body);

    private sealed class RecordingHandler(HttpStatusCode statusCode, string body) : HttpMessageHandler
    {
        public List<SentRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var sentBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new SentRequest(request.Method, request.RequestUri?.ToString(), request.Content?.Headers.ContentType?.MediaType, sentBody));
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }

    private static (HttpService Service, ToastRecorder Toasts) CreateService(HttpStatusCode statusCode, string body)
    {
        var httpClient = new HttpClient(new StubHandler(statusCode, body));
        var options = Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" });
        var toastService = new ToastService();
        return (new HttpService(httpClient, options, toastService), new ToastRecorder(toastService));
    }

    private sealed class ToastRecorder
    {
        public List<(string Message, ToastLevel Level)> Shown { get; } = [];

        public ToastRecorder(ToastService toastService)
        {
            toastService.OnShow += (message, level) => Shown.Add((message, level));
        }
    }

    private sealed class StubHandler(HttpStatusCode statusCode, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
    }
}
