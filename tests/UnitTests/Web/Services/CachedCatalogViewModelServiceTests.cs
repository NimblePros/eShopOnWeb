using Ardalis.Specification;
using Microsoft.eShopWeb.ApplicationCore.Entities;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Web.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Services;

public class CachedCatalogViewModelServiceTests : IDisposable
{
    private readonly IRepository<CatalogItem> _itemRepository = Substitute.For<IRepository<CatalogItem>>();
    private readonly IRepository<CatalogBrand> _brandRepository = Substitute.For<IRepository<CatalogBrand>>();
    private readonly IRepository<CatalogType> _typeRepository = Substitute.For<IRepository<CatalogType>>();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly CachedCatalogViewModelService _service;

    public CachedCatalogViewModelServiceTests()
    {
        _itemRepository.ListAsync(Arg.Any<ISpecification<CatalogItem>>(), Arg.Any<CancellationToken>())
            .Returns(_ => new List<CatalogItem> { new(1, 1, "Description", "Mug", 8.5m, "mug.png") });
        _itemRepository.CountAsync(Arg.Any<ISpecification<CatalogItem>>(), Arg.Any<CancellationToken>())
            .Returns(25);
        _brandRepository.ListAsync(Arg.Any<CancellationToken>())
            .Returns(_ => new List<CatalogBrand> { new("Azure"), new(".NET") });
        _typeRepository.ListAsync(Arg.Any<CancellationToken>())
            .Returns(_ => new List<CatalogType> { new("Mug"), new("T-Shirt") });

        var inner = new CatalogViewModelService(NullLoggerFactory.Instance,
            _itemRepository, _brandRepository, _typeRepository, Substitute.For<IUriComposer>());
        _service = new CachedCatalogViewModelService(_cache, inner);
    }

    public void Dispose() => _cache.Dispose();

    [Fact]
    public async Task GetCatalogItemsServesRepeatRequestFromCache()
    {
        var first = await _service.GetCatalogItems(0, 10, null, null);
        var second = await _service.GetCatalogItems(0, 10, null, null);

        Assert.Same(first, second);
        await _itemRepository.Received(1).ListAsync(Arg.Any<ISpecification<CatalogItem>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetCatalogItemsCachesEachPageSizeSeparately()
    {
        var tenPerPage = await _service.GetCatalogItems(0, 10, null, null);
        var fivePerPage = await _service.GetCatalogItems(0, 5, null, null);

        Assert.NotSame(tenPerPage, fivePerPage);
        Assert.Equal(3, tenPerPage.PaginationInfo!.TotalPages);
        Assert.Equal(5, fivePerPage.PaginationInfo!.TotalPages);
    }

    [Theory]
    [InlineData(1, null, null)]
    [InlineData(0, 1, null)]
    [InlineData(0, null, 1)]
    public async Task GetCatalogItemsCachesEachPageAndFilterSeparately(int pageIndex, int? brandId, int? typeId)
    {
        var unfiltered = await _service.GetCatalogItems(0, 10, null, null);
        var other = await _service.GetCatalogItems(pageIndex, 10, brandId, typeId);

        Assert.NotSame(unfiltered, other);
        await _itemRepository.Received(2).ListAsync(Arg.Any<ISpecification<CatalogItem>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetBrandsServesRepeatRequestFromCache()
    {
        var first = await _service.GetBrands();
        var second = await _service.GetBrands();

        Assert.Same(first, second);
        Assert.Equal(new[] { "All", ".NET", "Azure" }, first.Select(b => b.Text));
        await _brandRepository.Received(1).ListAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetTypesServesRepeatRequestFromCache()
    {
        var first = await _service.GetTypes();
        var second = await _service.GetTypes();

        Assert.Same(first, second);
        Assert.Equal(new[] { "All", "Mug", "T-Shirt" }, first.Select(t => t.Text));
        await _typeRepository.Received(1).ListAsync(Arg.Any<CancellationToken>());
    }
}
