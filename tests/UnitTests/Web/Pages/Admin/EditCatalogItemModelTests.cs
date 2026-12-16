using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.Web.Interfaces;
using Microsoft.eShopWeb.Web.Pages.Admin;
using Microsoft.eShopWeb.Web.ViewModels;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Pages.Admin;

public class EditCatalogItemModelTests
{
    private readonly ICatalogItemViewModelService _service = Substitute.For<ICatalogItemViewModelService>();

    [Fact]
    public async Task SavesCatalogItemAndRedirectsToAdminIndexGivenValidModel()
    {
        var catalogModel = new CatalogItemViewModel();
        var model = new EditCatalogItemModel(_service)
        {
            CatalogModel = catalogModel,
            PageContext = new PageContext()
        };

        var result = await model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Admin/Index", redirect.PageName);
        await _service.Received(1).UpdateCatalogItem(catalogModel);
    }

    [Fact]
    public async Task DoesNotSaveCatalogItemGivenInvalidModel()
    {
        var model = new EditCatalogItemModel(_service)
        {
            CatalogModel = new CatalogItemViewModel(),
            PageContext = new PageContext()
        };
        model.ModelState.AddModelError(nameof(CatalogItemViewModel), "Invalid");

        var result = await model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Admin/Index", redirect.PageName);
        await _service.DidNotReceiveWithAnyArgs().UpdateCatalogItem(default!);
    }
}
