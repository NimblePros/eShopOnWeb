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

public class CachedCatalogItemServiceDecoratorTests : IDisposable
{
    private const string CacheKey = "items";

    private readonly ILocalStorageService _localStorage = Substitute.For<ILocalStorageService>();
    private readonly ApiStub _api = new();
    private readonly HttpClient _httpClient;
    private readonly ToastService _toastService = new();
    private readonly CachedCatalogItemServiceDecorator _decorator;

    public CachedCatalogItemServiceDecoratorTests()
    {
        _httpClient = new HttpClient(_api);
        var httpService = new HttpService(_httpClient,
            Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" }),
            _toastService);
        var brandService = Substitute.For<ICatalogLookupDataService<CatalogBrand>>();
        brandService.List().Returns(Task.FromResult(new List<CatalogBrand>()));
        var typeService = Substitute.For<ICatalogLookupDataService<CatalogType>>();
        typeService.List().Returns(Task.FromResult(new List<CatalogType>()));
        var catalogItemService = new CatalogItemService(brandService, typeService, httpService,
            NullLogger<CatalogItemService>.Instance);

        _decorator = new CachedCatalogItemServiceDecorator(_localStorage, catalogItemService,
            NullLogger<CachedCatalogItemServiceDecorator>.Instance);
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _toastService.Dispose();
    }

    [Fact]
    public async Task ListReturnsCachedItemsWithoutCallingApiGivenFreshCacheEntry()
    {
        GivenCachedItems(DateTime.UtcNow, Item(1, "Cached mug"));

        var items = await _decorator.List();

        Assert.Equal("Cached mug", Assert.Single(items).Name);
        Assert.Empty(_api.Requests);
        Assert.Empty(StoredEntries());
    }

    [Fact]
    public async Task ListFetchesAndCachesItemsGivenNoCacheEntry()
    {
        _api.Respond("GET /catalog-items", Page(Item(1, "Mug"), Item(2, "Shirt")));

        var items = await _decorator.List();

        Assert.Equal(new[] { "Mug", "Shirt" }, items.Select(i => i.Name));
        Assert.Equal(new[] { "Mug", "Shirt" }, Assert.Single(StoredEntries()).Value.Select(i => i.Name));
        await _localStorage.DidNotReceive().RemoveItemAsync(CacheKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListRemovesExpiredEntryAndCachesFreshItemsGivenExpiredCacheEntry()
    {
        GivenCachedItems(DateTime.UtcNow.AddMinutes(-5), Item(1, "Stale mug"));
        _api.Respond("GET /catalog-items", Page(Item(1, "Fresh mug")));

        var items = await _decorator.List();

        Assert.Equal("Fresh mug", Assert.Single(items).Name);
        Assert.Equal("Fresh mug", Assert.Single(Assert.Single(StoredEntries()).Value).Name);
        await _localStorage.Received(1).RemoveItemAsync(CacheKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByIdReturnsMatchingItemFromCacheGivenFreshCacheEntry()
    {
        GivenCachedItems(DateTime.UtcNow, Item(1, "Mug"), Item(2, "Shirt"));

        var item = await _decorator.GetById(2);
        var missing = await _decorator.GetById(42);

        Assert.NotNull(item);
        Assert.Equal("Shirt", item.Name);
        Assert.Null(missing);
        Assert.Empty(_api.Requests);
    }

    [Fact]
    public async Task CreateReturnsCreatedItemAndRefreshesCachedList()
    {
        _api.Respond("POST /catalog-items", JsonSerializer.Serialize(new CreateCatalogItemResponse { CatalogItem = Item(3, "Cap") }));
        _api.Respond("GET /catalog-items", Page(Item(1, "Mug"), Item(3, "Cap")));

        var created = await _decorator.Create(new CreateCatalogItemRequest { Name = "Cap", Description = "A cap", Price = 5 });

        Assert.NotNull(created);
        Assert.Equal(3, created.Id);
        Assert.Equal(new[] { "Mug", "Cap" }, Assert.Single(StoredEntries()).Value.Select(i => i.Name));
        await _localStorage.Received(1).RemoveItemAsync(CacheKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EditReturnsEditedItemAndRefreshesCachedList()
    {
        _api.Respond("PUT /catalog-items", JsonSerializer.Serialize(new EditCatalogItemResult { CatalogItem = Item(1, "Renamed mug") }));
        _api.Respond("GET /catalog-items", Page(Item(1, "Renamed mug")));

        var edited = await _decorator.Edit(Item(1, "Renamed mug"));

        Assert.NotNull(edited);
        Assert.Equal("Renamed mug", edited.Name);
        Assert.Equal("Renamed mug", Assert.Single(Assert.Single(StoredEntries()).Value).Name);
        await _localStorage.Received(1).RemoveItemAsync(CacheKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteDeletesItemThroughApiAndRefreshesCachedList()
    {
        _api.Respond("DELETE /catalog-items/2", "");
        _api.Respond("GET /catalog-items", Page(Item(1, "Mug")));

        await _decorator.Delete(2);

        Assert.Contains("DELETE /catalog-items/2", _api.Requests);
        Assert.Equal("Mug", Assert.Single(Assert.Single(StoredEntries()).Value).Name);
        await _localStorage.Received(1).RemoveItemAsync(CacheKey, Arg.Any<CancellationToken>());
    }

    private void GivenCachedItems(DateTime createdUtc, params CatalogItem[] items)
    {
        // Built the way Blazored.LocalStorage deserializes a stored entry.
        var entry = new CacheEntry<List<CatalogItem>> { Value = items.ToList(), DateCreated = createdUtc };
        _localStorage.GetItemAsync<CacheEntry<List<CatalogItem>>>(CacheKey)
            .Returns(ValueTask.FromResult<CacheEntry<List<CatalogItem>>?>(entry));
    }

    private List<CacheEntry<List<CatalogItem>>> StoredEntries() =>
        _localStorage.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(ILocalStorageService.SetItemAsync)
                && Equals(c.GetArguments()[0], CacheKey))
            .Select(c => (CacheEntry<List<CatalogItem>>)c.GetArguments()[1]!)
            .ToList();

    private static CatalogItem Item(int id, string name) =>
        new() { Id = id, Name = name, Description = name, Price = 1 };

    private static string Page(params CatalogItem[] items) =>
        JsonSerializer.Serialize(new PagedCatalogItemResponse { CatalogItems = items.ToList(), PageCount = 1 });

    private sealed class ApiStub : HttpMessageHandler
    {
        private readonly Dictionary<string, string> _responses = [];

        public List<string> Requests { get; } = [];

        public void Respond(string methodAndPath, string body) => _responses[methodAndPath] = body;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var key = $"{request.Method} {request.RequestUri!.PathAndQuery}";
            Requests.Add(key);
            var response = _responses.TryGetValue(key, out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("") };
            return Task.FromResult(response);
        }
    }
}
