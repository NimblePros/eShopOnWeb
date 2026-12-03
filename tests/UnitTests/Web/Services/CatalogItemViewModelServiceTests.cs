using Microsoft.eShopWeb.ApplicationCore.Entities;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Web.Services;
using Microsoft.eShopWeb.Web.ViewModels;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Services;

public class CatalogItemViewModelServiceTests
{
    private readonly IRepository<CatalogItem> _repository = Substitute.For<IRepository<CatalogItem>>();
    private readonly CatalogItemViewModelService _service;
    private readonly CatalogItem _existing = new(2, 3, "Original description", "Original name", 10m, "item.png");

    public CatalogItemViewModelServiceTests()
    {
        _repository.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(_existing);
        _service = new CatalogItemViewModelService(_repository);
    }

    [Fact]
    public async Task UpdatesNameAndPriceAndKeepsDescription()
    {
        var viewModel = new CatalogItemViewModel { Id = 7, Name = "New name", Price = 12.5m, PictureUri = "ignored.png" };

        await _service.UpdateCatalogItem(viewModel);

        Assert.Equal("New name", _existing.Name);
        Assert.Equal(12.5m, _existing.Price);
        Assert.Equal("Original description", _existing.Description);
        Assert.Equal("item.png", _existing.PictureUri);
        await _repository.Received(1).UpdateAsync(_existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ThrowsAndSavesNothingWhenItemDoesNotExist()
    {
        var viewModel = new CatalogItemViewModel { Id = 99, Name = "New name", Price = 12.5m };

        await Assert.ThrowsAsync<ArgumentNullException>(() => _service.UpdateCatalogItem(viewModel));

        await _repository.DidNotReceive().UpdateAsync(Arg.Any<CatalogItem>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ThrowsAndSavesNothingWhenPriceIsNotPositive()
    {
        var viewModel = new CatalogItemViewModel { Id = 7, Name = "New name", Price = 0m };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateCatalogItem(viewModel));

        Assert.Equal(10m, _existing.Price);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<CatalogItem>(), Arg.Any<CancellationToken>());
    }
}
