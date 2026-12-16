using System;
using System.Linq;
using System.Threading.Tasks;
using BlazorAdmin.JavaScript;
using BlazorAdmin.Pages.CatalogItemPage;
using BlazorShared.Interfaces;
using BlazorShared.Models;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;
using static Microsoft.eShopWeb.UnitTests.BlazorAdmin.ComponentTestHelpers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages.CatalogItemPage;

[Collection("BlazorAdmin components")]
public class DeleteTests : BunitContext
{
    private readonly ICatalogItemService _catalogItemService = Substitute.For<ICatalogItemService>();

    public DeleteTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        Services.AddSingleton(_catalogItemService);
    }

    [Fact]
    public async Task ShowsItemToDeleteGivenOpened()
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var cut = RenderDelete();

        await cut.InvokeAsync(() => cut.Instance.Open(7));

        Assert.True(IsDialogShown(cut));
        Assert.Equal("Delete Mug", cut.Find("h5").TextContent.Trim());
        Assert.Equal(new[] { "Mug", "Ceramic mug", "Contoso", "Kitchen", "12" },
            cut.FindAll("dd").Select(dd => dd.TextContent.Trim()));
        Assert.Equal("https://localhost/images/7.png", cut.Find("img").GetAttribute("src"));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Fact]
    public async Task ShowsNoPictureGivenItemWithoutPictureUri()
    {
        var item = Mug();
        item.PictureUri = string.Empty;
        _catalogItemService.GetById(7).Returns(item);
        var cut = RenderDelete();

        await cut.InvokeAsync(() => cut.Instance.Open(7));

        Assert.Empty(cut.FindAll("img"));
        Assert.Equal("Delete Mug", cut.Find("h5").TextContent.Trim());
    }

    [Fact]
    public async Task DeletesItemRaisesOnSaveClickAndHidesDialogGivenDeleteClicked()
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var saved = 0;
        var cut = RenderDelete(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open(7));

        await Button(cut, "Delete").ClickAsync(new MouseEventArgs());

        _ = _catalogItemService.Received(1).Delete(7);
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("×")]
    public async Task HidesDialogWithoutDeletingGivenCancelButtonClicked(string buttonText)
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var saved = 0;
        var cut = RenderDelete(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open(7));

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _catalogItemService.DidNotReceive().Delete(Arg.Any<int>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    private IRenderedComponent<Delete> RenderDelete(Action? onSaveClick = null) =>
        Render<Delete>(parameters => parameters
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));

    private static CatalogItem Mug() => new()
    {
        Id = 7,
        Name = "Mug",
        Description = "Ceramic mug",
        CatalogBrandId = 1,
        CatalogBrand = "Contoso",
        CatalogTypeId = 1,
        CatalogType = "Kitchen",
        Price = 12m,
        PictureUri = "https://localhost/images/7.png",
    };
}
