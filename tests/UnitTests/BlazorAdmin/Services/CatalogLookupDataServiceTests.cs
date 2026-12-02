using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BlazorAdmin.Services;
using BlazorShared;
using BlazorShared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Services;

public class CatalogLookupDataServiceTests
{
    [Fact]
    public async Task ListRequestsCatalogBrandsEndpointNamedByEndpointAttribute()
    {
        var handler = new RecordingHandler("""{"CatalogBrands":[{"id":1,"name":"Azure"}]}""");
        var service = new CatalogLookupDataService<CatalogBrand, CatalogBrandResponse>(
            new HttpClient(handler),
            Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" }),
            NullLogger<CatalogLookupDataService<CatalogBrand, CatalogBrandResponse>>.Instance);

        var brands = await service.List();

        Assert.Equal(new Uri("https://api.test/catalog-brands"), handler.RequestUri);
        Assert.Equal("Azure", Assert.Single(brands).Name);
    }

    [Fact]
    public async Task ListRequestsCatalogTypesEndpointNamedByEndpointAttribute()
    {
        var handler = new RecordingHandler("""{"CatalogTypes":[{"id":2,"name":"Mug"}]}""");
        var service = new CatalogLookupDataService<CatalogType, CatalogTypeResponse>(
            new HttpClient(handler),
            Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" }),
            NullLogger<CatalogLookupDataService<CatalogType, CatalogTypeResponse>>.Instance);

        var types = await service.List();

        Assert.Equal(new Uri("https://api.test/catalog-types"), handler.RequestUri);
        Assert.Equal("Mug", Assert.Single(types).Name);
    }

    private sealed class RecordingHandler(string body) : HttpMessageHandler
    {
        public Uri RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
