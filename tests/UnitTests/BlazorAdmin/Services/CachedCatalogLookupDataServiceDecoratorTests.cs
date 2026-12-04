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
using BlazorShared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Services;

public class CachedCatalogLookupDataServiceDecoratorTests : IDisposable
{
    private const string CacheKey = nameof(CatalogBrand);

    private readonly ILocalStorageService _localStorage = Substitute.For<ILocalStorageService>();
    private readonly ApiStub _api = new();
    private readonly HttpClient _httpClient;
    private readonly CachedCatalogLookupDataServiceDecorator<CatalogBrand, CatalogBrandResponse> _decorator;

    public CachedCatalogLookupDataServiceDecoratorTests()
    {
        _httpClient = new HttpClient(_api);
        var brandService = new CatalogLookupDataService<CatalogBrand, CatalogBrandResponse>(_httpClient,
            Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" }),
            NullLogger<CatalogLookupDataService<CatalogBrand, CatalogBrandResponse>>.Instance);

        _decorator = new CachedCatalogLookupDataServiceDecorator<CatalogBrand, CatalogBrandResponse>(_localStorage, brandService,
            NullLogger<CachedCatalogLookupDataServiceDecorator<CatalogBrand, CatalogBrandResponse>>.Instance);
    }

    public void Dispose() => _httpClient.Dispose();

    [Fact]
    public async Task ListReturnsCachedLookupDataWithoutCallingApiGivenFreshCacheEntry()
    {
        GivenCachedBrands(DateTime.UtcNow, Brand(1, "Cached brand"));

        var brands = await _decorator.List();

        Assert.Equal("Cached brand", Assert.Single(brands).Name);
        Assert.Empty(_api.Requests);
        Assert.Empty(StoredEntries());
    }

    [Fact]
    public async Task ListFetchesFromLookupEndpointAndCachesUnderTypeNameGivenNoCacheEntry()
    {
        _api.Respond("/catalog-brands", Brands(Brand(1, ".NET"), Brand(2, "Azure")));

        var brands = await _decorator.List();

        Assert.Equal(new[] { ".NET", "Azure" }, brands.Select(b => b.Name));
        Assert.Equal(new[] { ".NET", "Azure" }, Assert.Single(StoredEntries()).Value.Select(b => b.Name));
        await _localStorage.DidNotReceive().RemoveItemAsync(CacheKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListRemovesExpiredEntryAndCachesFreshLookupDataGivenExpiredCacheEntry()
    {
        GivenCachedBrands(DateTime.UtcNow.AddMinutes(-5), Brand(1, "Stale brand"));
        _api.Respond("/catalog-brands", Brands(Brand(1, "Fresh brand")));

        var brands = await _decorator.List();

        Assert.Equal("Fresh brand", Assert.Single(brands).Name);
        Assert.Equal("Fresh brand", Assert.Single(Assert.Single(StoredEntries()).Value).Name);
        await _localStorage.Received(1).RemoveItemAsync(CacheKey, Arg.Any<CancellationToken>());
    }

    private void GivenCachedBrands(DateTime createdUtc, params CatalogBrand[] brands)
    {
        // Built the way Blazored.LocalStorage deserializes a stored entry.
        var entry = new CacheEntry<List<CatalogBrand>> { Value = brands.ToList(), DateCreated = createdUtc };
        _localStorage.GetItemAsync<CacheEntry<List<CatalogBrand>>>(CacheKey)
            .Returns(ValueTask.FromResult<CacheEntry<List<CatalogBrand>>?>(entry));
    }

    private List<CacheEntry<List<CatalogBrand>>> StoredEntries() =>
        _localStorage.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(ILocalStorageService.SetItemAsync)
                && Equals(c.GetArguments()[0], CacheKey))
            .Select(c => (CacheEntry<List<CatalogBrand>>)c.GetArguments()[1]!)
            .ToList();

    private static CatalogBrand Brand(int id, string name) => new() { Id = id, Name = name };

    private static string Brands(params CatalogBrand[] brands) =>
        JsonSerializer.Serialize(new CatalogBrandResponse { List = brands.ToList() });

    private sealed class ApiStub : HttpMessageHandler
    {
        private readonly Dictionary<string, string> _responses = [];

        public List<string> Requests { get; } = [];

        public void Respond(string path, string body) => _responses[path] = body;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.PathAndQuery;
            Requests.Add(path);
            var response = _responses.TryGetValue(path, out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("") };
            return Task.FromResult(response);
        }
    }
}
