using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BlazorAdmin.Services;
using BlazorShared;
using BlazorShared.Interfaces;
using BlazorShared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Services;

public class CatalogItemServiceTests
{
    private const string MugJson = """{"id":7,"name":"Mug","catalogBrandId":2,"catalogTypeId":1,"price":4.5}""";
    private const string CapJson = """{"id":8,"name":"Cap","catalogBrandId":1,"catalogTypeId":2,"price":12}""";

    [Fact]
    public async Task ListReturnsItemsWithBrandAndTypeNamesFromLookups()
    {
        var (service, handler) = CreateService(HttpStatusCode.OK, $$"""{"catalogItems":[{{MugJson}},{{CapJson}}],"pageCount":1}""");

        var items = await service.List();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/catalog-items", request.Uri);
        AssertMugAndCapWithLookupNames(items);
    }

    [Fact]
    public async Task ListPagedReturnsFirstPageWithBrandAndTypeNamesFromLookups()
    {
        var (service, handler) = CreateService(HttpStatusCode.OK, $$"""{"catalogItems":[{{MugJson}},{{CapJson}}],"pageCount":3}""");

        var items = await service.ListPaged(10);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/catalog-items?PageSize=10", request.Uri);
        AssertMugAndCapWithLookupNames(items);
    }

    [Fact]
    public async Task GetByIdReturnsItemWithBrandAndTypeNamesFromLookups()
    {
        var (service, handler) = CreateService(HttpStatusCode.OK, $$"""{"catalogItem":{{MugJson}}}""");

        var item = await service.GetById(7);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/catalog-items/7", request.Uri);
        Assert.Equal(7, item.Id);
        Assert.Equal("Mug", item.Name);
        Assert.Equal("Azure", item.CatalogBrand);
        Assert.Equal("Mug Type", item.CatalogType);
    }

    [Fact]
    public async Task CreateReturnsCreatedItemGivenApiAcceptsRequest()
    {
        var (service, handler) = CreateService(HttpStatusCode.Created, $$"""{"catalogItem":{{MugJson}}}""");

        var created = await service.Create(new CreateCatalogItemRequest { Name = "Mug", Description = "A mug", CatalogBrandId = 2, CatalogTypeId = 1, Price = 4.5m });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.test/catalog-items", request.Uri);
        Assert.NotNull(request.Body);
        using var sent = JsonDocument.Parse(request.Body);
        Assert.Equal("Mug", sent.RootElement.GetProperty("Name").GetString());
        Assert.Equal(2, sent.RootElement.GetProperty("CatalogBrandId").GetInt32());
        Assert.NotNull(created);
        Assert.Equal(7, created.Id);
    }

    [Fact]
    public async Task CreateReturnsNullGivenApiRejectsRequest()
    {
        var (service, _) = CreateService(HttpStatusCode.BadRequest, """{"statusCode":400,"message":"One or more errors occurred!","errors":{"name":["Name is required."]}}""");

        var created = await service.Create(new CreateCatalogItemRequest());

        Assert.Null(created);
    }

    [Fact]
    public async Task EditReturnsUpdatedItemGivenApiAcceptsRequest()
    {
        var (service, handler) = CreateService(HttpStatusCode.OK, $$"""{"catalogItem":{{MugJson}}}""");

        var updated = await service.Edit(new CatalogItem { Id = 7, Name = "Mug", Description = "A mug", Price = 4.5m });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("https://api.test/catalog-items", request.Uri);
        Assert.NotNull(request.Body);
        using var sent = JsonDocument.Parse(request.Body);
        Assert.Equal(7, sent.RootElement.GetProperty("Id").GetInt32());
        Assert.NotNull(updated);
        Assert.Equal(7, updated.Id);
        Assert.Equal(4.5m, updated.Price);
    }

    [Fact]
    public async Task EditReturnsNullGivenApiRejectsRequest()
    {
        var (service, _) = CreateService(HttpStatusCode.BadRequest, """{"statusCode":400,"message":"One or more errors occurred!","errors":{"price":["Price is too high."]}}""");

        var updated = await service.Edit(new CatalogItem { Id = 7, Name = "Mug", Description = "A mug", Price = 5000m });

        Assert.Null(updated);
    }

    [Theory]
    [InlineData("List")]
    [InlineData("ListPaged")]
    [InlineData("GetById")]
    public async Task ReturnsItemWithoutBrandAndTypeNamesGivenIdsMissingFromLookups(string operation)
    {
        const string orphanJson = """{"id":9,"name":"Orphan","catalogBrandId":42,"catalogTypeId":43,"price":1}""";
        var body = operation == "GetById"
            ? $$"""{"catalogItem":{{orphanJson}}}"""
            : $$"""{"catalogItems":[{{orphanJson}}],"pageCount":1}""";
        var (service, _) = CreateService(HttpStatusCode.OK, body);

        var item = operation switch
        {
            "List" => Assert.Single(await service.List()),
            "ListPaged" => Assert.Single(await service.ListPaged(10)),
            _ => await service.GetById(9),
        };

        Assert.Equal(9, item.Id);
        Assert.Null(item.CatalogBrand);
        Assert.Null(item.CatalogType);
    }

    [Fact]
    public async Task DeleteSendsDeleteRequestForItem()
    {
        var (service, handler) = CreateService(HttpStatusCode.NoContent, "");

        await service.Delete(7);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("https://api.test/catalog-items/7", request.Uri);
    }

    private static void AssertMugAndCapWithLookupNames(List<CatalogItem> items)
    {
        Assert.Collection(items,
            mug =>
            {
                Assert.Equal(7, mug.Id);
                Assert.Equal("Azure", mug.CatalogBrand);
                Assert.Equal("Mug Type", mug.CatalogType);
            },
            cap =>
            {
                Assert.Equal(8, cap.Id);
                Assert.Equal(".NET", cap.CatalogBrand);
                Assert.Equal("Cap Type", cap.CatalogType);
            });
    }

    private static (CatalogItemService Service, RecordingHandler Handler) CreateService(HttpStatusCode statusCode, string body)
    {
        var brandService = Substitute.For<ICatalogLookupDataService<CatalogBrand>>();
        brandService.List().Returns(new List<CatalogBrand>
        {
            new() { Id = 1, Name = ".NET" },
            new() { Id = 2, Name = "Azure" },
        });
        var typeService = Substitute.For<ICatalogLookupDataService<CatalogType>>();
        typeService.List().Returns(new List<CatalogType>
        {
            new() { Id = 1, Name = "Mug Type" },
            new() { Id = 2, Name = "Cap Type" },
        });

        var handler = new RecordingHandler(statusCode, body);
        var options = Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" });
        var httpService = new HttpService(new HttpClient(handler), options, new ToastService());

        return (new CatalogItemService(brandService, typeService, httpService, NullLogger<CatalogItemService>.Instance), handler);
    }

    private sealed record SentRequest(HttpMethod Method, string? Uri, string? Body);

    private sealed class RecordingHandler(HttpStatusCode statusCode, string body) : HttpMessageHandler
    {
        public List<SentRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var sentBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new SentRequest(request.Method, request.RequestUri?.ToString(), sentBody));
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
