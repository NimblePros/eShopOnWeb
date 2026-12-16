using System;
using System.Collections.Generic;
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
public class DetailsTests : BunitContext
{
    private readonly ICatalogItemService _catalogItemService = Substitute.For<ICatalogItemService>();

    public DetailsTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        Services.AddSingleton(_catalogItemService);
    }

    [Fact]
    public async Task ShowsItemFetchedByIdGivenOpened()
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var cut = RenderDetails();

        await cut.InvokeAsync(() => cut.Instance.Open(7));

        Assert.True(IsDialogShown(cut));
        Assert.Equal("Details Mug", cut.Find("h5").TextContent.Trim());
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
        var cut = RenderDetails();

        await cut.InvokeAsync(() => cut.Instance.Open(7));

        Assert.Empty(cut.FindAll("img"));
        Assert.Equal("Details Mug", cut.Find("h5").TextContent.Trim());
    }

    [Theory]
    [InlineData("Close")]
    [InlineData("×")]
    public async Task HidesDialogGivenCloseButtonClicked(string buttonText)
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var editedIds = new List<int>();
        var cut = RenderDetails(editedIds.Add);
        await cut.InvokeAsync(() => cut.Instance.Open(7));

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        Assert.True(IsDialogHidden(cut));
        Assert.Empty(editedIds);
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Fact]
    public async Task RaisesOnEditClickWithItemIdAndHidesDialogGivenEditClicked()
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var editedIds = new List<int>();
        var cut = RenderDetails(editedIds.Add);
        await cut.InvokeAsync(() => cut.Instance.Open(7));

        await Button(cut, "Edit").ClickAsync(new MouseEventArgs());

        Assert.Equal(7, Assert.Single(editedIds));
        Assert.True(IsDialogHidden(cut));
    }

    private IRenderedComponent<Details> RenderDetails(Action<int>? onEditClick = null) =>
        Render<Details>(parameters => parameters
            .Add(p => p.OnEditClick, onEditClick ?? (_ => { })));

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
