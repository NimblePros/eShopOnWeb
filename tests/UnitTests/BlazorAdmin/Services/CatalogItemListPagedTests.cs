using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BlazorAdmin.Services;
using Blazored.LocalStorage;
using BlazorShared;
using BlazorShared.Interfaces;
using BlazorShared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Services;

/// <summary>
/// ListPaged, through CatalogItemService and its local-storage cache, CachedCatalogItemServiceDecorator.
/// </summary>
public sealed class CatalogItemListPagedTests : IDisposable
{
    private readonly ApiStub _api = new();
    private readonly HttpClient _httpClient;
    private readonly ToastService _toastService = new();
    private readonly CatalogItemService _service;
    private readonly CachedCatalogItemServiceDecorator _cachedService;

    public CatalogItemListPagedTests()
    {
        _httpClient = new HttpClient(_api);
        var httpService = new HttpService(_httpClient,
            Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" }), _toastService);
        var brandService = Substitute.For<ICatalogLookupDataService<CatalogBrand>>();
        brandService.List().Returns(new List<CatalogBrand>());
        var typeService = Substitute.For<ICatalogLookupDataService<CatalogType>>();
        typeService.List().Returns(new List<CatalogType>());
        _service = new CatalogItemService(brandService, typeService, httpService, NullLogger<CatalogItemService>.Instance);
        _cachedService = new CachedCatalogItemServiceDecorator(InMemoryLocalStorage(), _service,
            NullLogger<CachedCatalogItemServiceDecorator>.Instance);
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _toastService.Dispose();
    }

    [Theory]
    [InlineData(2)]
    [InlineData(25)]
    public async Task RequestsTheGivenPageSize(int pageSize)
    {
        _api.Respond($"GET /catalog-items?PageSize={pageSize}", Page(Item(1, "Mug")));

        var items = await _service.ListPaged(pageSize);

        Assert.Equal("Mug", Assert.Single(items).Name);
        Assert.Equal($"GET /catalog-items?PageSize={pageSize}", Assert.Single(_api.Requests));
    }

    [Fact]
    public async Task CachedListPagedDoesNotReturnTheCachedFullList()
    {
        _api.Respond("GET /catalog-items", Page(Item(1, "Mug"), Item(2, "Cap"), Item(3, "Shirt")));
        _api.Respond("GET /catalog-items?PageSize=2", Page(Item(1, "Mug"), Item(2, "Cap")));

        await _cachedService.List();
        var items = await _cachedService.ListPaged(2);

        Assert.Equal(new[] { "Mug", "Cap" }, items.Select(i => i.Name));
    }

    [Fact]
    public async Task CachedListDoesNotReturnACachedPage()
    {
        _api.Respond("GET /catalog-items", Page(Item(1, "Mug"), Item(2, "Cap"), Item(3, "Shirt")));
        _api.Respond("GET /catalog-items?PageSize=2", Page(Item(1, "Mug"), Item(2, "Cap")));

        await _cachedService.ListPaged(2);
        var items = await _cachedService.List();

        Assert.Equal(new[] { "Mug", "Cap", "Shirt" }, items.Select(i => i.Name));
    }

    [Fact]
    public async Task CachedListPagedFetchesAgainAfterAnItemIsDeleted()
    {
        _api.Respond("GET /catalog-items?PageSize=2", Page(Item(1, "Mug"), Item(2, "Cap")));
        await _cachedService.ListPaged(2);

        _api.Respond("DELETE /catalog-items/1", "{}");
        _api.Respond("GET /catalog-items", Page(Item(2, "Cap"), Item(3, "Shirt")));
        _api.Respond("GET /catalog-items?PageSize=2", Page(Item(2, "Cap"), Item(3, "Shirt")));
        await _cachedService.Delete(1);
        var items = await _cachedService.ListPaged(2);

        Assert.Equal(new[] { "Cap", "Shirt" }, items.Select(i => i.Name));
    }

    private static ILocalStorageService InMemoryLocalStorage()
    {
        var store = new Dictionary<string, CacheEntry<List<CatalogItem>>>();
        var storage = Substitute.For<ILocalStorageService>();
        storage.GetItemAsync<CacheEntry<List<CatalogItem>>>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => ValueTask.FromResult<CacheEntry<List<CatalogItem>>?>(store.GetValueOrDefault(call.ArgAt<string>(0))));
        storage.SetItemAsync(Arg.Any<string>(), Arg.Any<CacheEntry<List<CatalogItem>>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                store[call.ArgAt<string>(0)] = call.ArgAt<CacheEntry<List<CatalogItem>>>(1);
                return ValueTask.CompletedTask;
            });
        storage.RemoveItemAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                store.Remove(call.ArgAt<string>(0));
                return ValueTask.CompletedTask;
            });
        return storage;
    }

    private static CatalogItem Item(int id, string name) =>
        new() { Id = id, Name = name, Description = name, Price = 1 };

    private static string Page(params CatalogItem[] items) =>
        JsonSerializer.Serialize(new PagedCatalogItemResponse { CatalogItems = items.ToList(), PageCount = 1 });

    private sealed class ApiStub : HttpMessageHandler
    {
        private readonly Dictionary<string, string> _responses = [];

        public List<string> Requests { get; } = [];

        public void Respond(string methodAndPath, string json) => _responses[methodAndPath] = json;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var key = $"{request.Method} {request.RequestUri!.PathAndQuery}";
            Requests.Add(key);
            return Task.FromResult(_responses.TryGetValue(key, out var json)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("") });
        }
    }
}
