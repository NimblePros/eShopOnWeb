using Microsoft.eShopWeb.ApplicationCore.Entities;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Specifications;
using Microsoft.eShopWeb.UnitTests.Builders;
using Microsoft.eShopWeb.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Services;

public class CatalogViewModelServiceTests
{
    private const int ItemsPerPage = 10;

    private readonly IRepository<CatalogItem> _itemRepository = Substitute.For<IRepository<CatalogItem>>();
    private readonly IRepository<CatalogBrand> _brandRepository = Substitute.For<IRepository<CatalogBrand>>();
    private readonly IRepository<CatalogType> _typeRepository = Substitute.For<IRepository<CatalogType>>();
    private readonly IUriComposer _uriComposer = Substitute.For<IUriComposer>();
    private readonly CatalogViewModelService _service;

    public CatalogViewModelServiceTests()
    {
        _uriComposer.ComposePicUri(Arg.Any<string>()).Returns(call => $"https://cdn.test/{call.Arg<string>()}");
        _brandRepository.ListAsync(Arg.Any<CancellationToken>()).Returns(new List<CatalogBrand>());
        _typeRepository.ListAsync(Arg.Any<CancellationToken>()).Returns(new List<CatalogType>());
        _service = new CatalogViewModelService(NullLoggerFactory.Instance, _itemRepository, _brandRepository,
            _typeRepository, _uriComposer);
    }

    [Fact]
    public async Task DisablesNextAndEnablesPreviousGivenLastPage()
    {
        ArrangeCatalog(totalItems: 25, itemsOnPage: 5);

        var result = await _service.GetCatalogItems(2, ItemsPerPage, null, null);

        Assert.NotNull(result.PaginationInfo);
        Assert.Equal(3, result.PaginationInfo.TotalPages);
        Assert.Equal(2, result.PaginationInfo.ActualPage);
        Assert.Equal(5, result.PaginationInfo.ItemsPerPage);
        Assert.Equal("is-disabled", result.PaginationInfo.Next);
        Assert.Equal("", result.PaginationInfo.Previous);
    }

    [Fact]
    public async Task EnablesNextAndPreviousGivenMiddlePage()
    {
        ArrangeCatalog(totalItems: 25, itemsOnPage: ItemsPerPage);

        var result = await _service.GetCatalogItems(1, ItemsPerPage, null, null);

        Assert.NotNull(result.PaginationInfo);
        Assert.Equal("", result.PaginationInfo.Next);
        Assert.Equal("", result.PaginationInfo.Previous);
    }

    [Fact]
    public async Task DisablesNextAndPreviousGivenSinglePage()
    {
        ArrangeCatalog(totalItems: 4, itemsOnPage: 4);

        var result = await _service.GetCatalogItems(0, ItemsPerPage, null, null);

        Assert.NotNull(result.PaginationInfo);
        Assert.Equal(1, result.PaginationInfo.TotalPages);
        Assert.Equal("is-disabled", result.PaginationInfo.Next);
        Assert.Equal("is-disabled", result.PaginationInfo.Previous);
    }

    [Fact]
    public async Task ReturnsAppliedFiltersAndMappedItemsGivenBrandAndType()
    {
        var item = new CatalogItem(3, 2, "Description", "Mug", 8.5m, "mug.png").WithId(42);
        _itemRepository.ListAsync(Arg.Any<CatalogFilterPaginatedSpecification>(), Arg.Any<CancellationToken>())
            .Returns(new List<CatalogItem> { item });
        _itemRepository.CountAsync(Arg.Any<CatalogFilterSpecification>(), Arg.Any<CancellationToken>()).Returns(1);

        var result = await _service.GetCatalogItems(0, ItemsPerPage, 2, 3);

        Assert.Equal(2, result.BrandFilterApplied);
        Assert.Equal(3, result.TypesFilterApplied);
        var mapped = Assert.Single(result.CatalogItems);
        Assert.Equal(42, mapped.Id);
        Assert.Equal("Mug", mapped.Name);
        Assert.Equal(8.5m, mapped.Price);
        Assert.Equal("https://cdn.test/mug.png", mapped.PictureUri);
    }

    private void ArrangeCatalog(int totalItems, int itemsOnPage)
    {
        var items = Enumerable.Range(1, itemsOnPage)
            .Select(i => new CatalogItem(1, 1, $"Description {i}", $"Item {i}", i, $"item{i}.png").WithId(i))
            .ToList();
        _itemRepository.ListAsync(Arg.Any<CatalogFilterPaginatedSpecification>(), Arg.Any<CancellationToken>())
            .Returns(items);
        _itemRepository.CountAsync(Arg.Any<CatalogFilterSpecification>(), Arg.Any<CancellationToken>())
            .Returns(totalItems);
    }
}
