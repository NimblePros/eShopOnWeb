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
public class EditTests : BunitContext
{
    private static readonly CatalogBrand[] Brands =
    {
        new CatalogBrand { Id = 1, Name = "Contoso" },
        new CatalogBrand { Id = 2, Name = "Fabrikam" },
    };

    private static readonly CatalogType[] Types =
    {
        new CatalogType { Id = 1, Name = "Kitchen" },
        new CatalogType { Id = 2, Name = "Apparel" },
    };

    private readonly ICatalogItemService _catalogItemService = Substitute.For<ICatalogItemService>();

    public EditTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        Services.AddSingleton(_catalogItemService);
    }

    [Fact]
    public async Task ShowsItemValuesInFormGivenOpened()
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var cut = RenderEdit();

        await cut.InvokeAsync(() => cut.Instance.Open(7));

        Assert.True(IsDialogShown(cut));
        Assert.Equal("Edit Mug", cut.Find("h5").TextContent.Trim());
        Assert.Equal("Mug", cut.FindAll("input")[0].GetAttribute("value"));
        Assert.Equal("Ceramic mug", cut.FindAll("input")[1].GetAttribute("value"));
        Assert.Equal("12", cut.FindAll("input")[2].GetAttribute("value"));
        Assert.Equal(new[] { "Contoso", "Fabrikam" }, OptionTexts(cut, 0));
        Assert.Equal(new[] { "Kitchen", "Apparel" }, OptionTexts(cut, 1));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Theory]
    [InlineData("https://localhost/images/7.png", null, "https://localhost/images/7.png")]
    [InlineData("https://localhost/images/7.png", "iVBORw0KGgo=", "data:image/png;base64, iVBORw0KGgo=")]
    [InlineData(null, null, null)]
    public async Task ShowsPicturePreviewGivenItemPicture(string? pictureUri, string? pictureBase64, string? expectedSource)
    {
        var item = Mug();
        item.PictureUri = pictureUri;
        item.PictureBase64 = pictureBase64;
        _catalogItemService.GetById(7).Returns(item);
        var cut = RenderEdit();

        await cut.InvokeAsync(() => cut.Instance.Open(7));

        Assert.Equal(expectedSource, cut.FindAll("img").Select(img => img.GetAttribute("src")).SingleOrDefault());
    }

    [Fact]
    public async Task SavesEnteredValuesRaisesOnSaveClickAndHidesDialogGivenValidForm()
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open(7));

        await cut.FindAll("input")[0].ChangeAsync("Travel mug");
        await cut.FindAll("select")[0].ChangeAsync("2");
        await cut.FindAll("input")[2].ChangeAsync("15");
        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _catalogItemService.Received(1).Edit(Arg.Is<CatalogItem>(item =>
            item.Id == 7
            && item.Name == "Travel mug"
            && item.Description == "Ceramic mug"
            && item.CatalogBrandId == 2
            && item.CatalogTypeId == 1
            && item.Price == 15m));
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Fact]
    public async Task ShowsRequiredNameMessageAndKeepsDialogOpenGivenNameCleared()
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open(7));

        await cut.FindAll("input")[0].ChangeAsync(string.Empty);
        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        Assert.Contains("The Name field is required",
            cut.FindAll(".validation-message").Select(message => message.TextContent.Trim()));
        _ = _catalogItemService.DidNotReceive().Edit(Arg.Any<CatalogItem>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("×")]
    public async Task HidesDialogWithoutSavingGivenCancelButtonClicked(string buttonText)
    {
        _catalogItemService.GetById(7).Returns(Mug());
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open(7));
        await cut.FindAll("input")[0].ChangeAsync("Travel mug");

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _catalogItemService.DidNotReceive().Edit(Arg.Any<CatalogItem>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    private IRenderedComponent<Edit> RenderEdit(Action? onSaveClick = null) =>
        Render<Edit>(parameters => parameters
            .Add(p => p.Brands, Brands)
            .Add(p => p.Types, Types)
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

    private static IEnumerable<string> OptionTexts(IRenderedComponent<Edit> cut, int selectIndex) =>
        cut.FindAll("select")[selectIndex].QuerySelectorAll("option").Select(option => option.TextContent.Trim());
}
