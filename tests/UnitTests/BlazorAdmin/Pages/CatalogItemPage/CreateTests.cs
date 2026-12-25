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
public class CreateTests : BunitContext
{
    private static readonly CatalogBrand[] Brands =
    {
        new CatalogBrand { Id = 3, Name = "Contoso" },
        new CatalogBrand { Id = 4, Name = "Fabrikam" },
    };

    private static readonly CatalogType[] Types =
    {
        new CatalogType { Id = 5, Name = "Kitchen" },
        new CatalogType { Id = 6, Name = "Apparel" },
    };

    private readonly ICatalogItemService _catalogItemService = Substitute.For<ICatalogItemService>();

    public CreateTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        Services.AddSingleton(_catalogItemService);
        _catalogItemService.Create(Arg.Any<CreateCatalogItemRequest>()).Returns(new CatalogItem { Id = 10 });
    }

    [Fact]
    public async Task CreatesItemWithFirstBrandAndTypeGivenSelectionLeftUnchanged()
    {
        var cut = RenderCreate();

        await cut.InvokeAsync(() => cut.Instance.Open());

        Assert.True(IsDialogShown(cut));
        Assert.Equal(new[] { "Contoso", "Fabrikam" }, OptionTexts(cut, 0));
        Assert.Equal(new[] { "Kitchen", "Apparel" }, OptionTexts(cut, 1));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);

        await FillForm(cut, "Mug", "Ceramic mug", "12");
        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _catalogItemService.Received(1).Create(Arg.Is<CreateCatalogItemRequest>(request =>
            request.CatalogBrandId == 3 && request.CatalogTypeId == 5));
    }

    [Fact]
    public async Task CreatesItemWithEnteredValuesRaisesOnSaveClickAndHidesDialogGivenValidForm()
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());

        await FillForm(cut, "Travel mug", "Stainless steel mug", "15");
        await cut.FindAll("select")[0].ChangeAsync("4");
        await cut.FindAll("select")[1].ChangeAsync("6");
        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _catalogItemService.Received(1).Create(Arg.Is<CreateCatalogItemRequest>(request =>
            request.Name == "Travel mug"
            && request.Description == "Stainless steel mug"
            && request.CatalogBrandId == 4
            && request.CatalogTypeId == 6
            && request.Price == 15m));
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Fact]
    public async Task ShowsRequiredMessagesAndDoesNotCreateGivenEmptyForm()
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        var messages = cut.FindAll(".validation-message").Select(message => message.TextContent.Trim()).ToList();
        Assert.Contains("The Name field is required", messages);
        Assert.Contains("The Description field is required", messages);
        _ = _catalogItemService.DidNotReceive().Create(Arg.Any<CreateCatalogItemRequest>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
    }

    [Fact]
    public async Task KeepsDialogOpenWithoutRaisingOnSaveClickGivenServiceReturnsNoItem()
    {
        _catalogItemService.Create(Arg.Any<CreateCatalogItemRequest>()).Returns((CatalogItem?)null);
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        await FillForm(cut, "Mug", "Ceramic mug", "12");

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _catalogItemService.Received(1).Create(Arg.Any<CreateCatalogItemRequest>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
        Assert.Equal("Mug", cut.FindAll("input")[0].GetAttribute("value"));
        JSInterop.VerifyNotInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("×")]
    public async Task HidesDialogWithoutCreatingGivenCancelButtonClicked(string buttonText)
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        await FillForm(cut, "Mug", "Ceramic mug", "12");

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _catalogItemService.DidNotReceive().Create(Arg.Any<CreateCatalogItemRequest>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Fact]
    public async Task ShowsEmptyFormGivenReopenedAfterCancel()
    {
        var cut = RenderCreate();
        await cut.InvokeAsync(() => cut.Instance.Open());
        await FillForm(cut, "Mug", "Ceramic mug", "12");
        await Button(cut, "Cancel").ClickAsync(new MouseEventArgs());

        await cut.InvokeAsync(() => cut.Instance.Open());

        Assert.True(IsDialogShown(cut));
        Assert.True(string.IsNullOrEmpty(cut.FindAll("input")[0].GetAttribute("value")));
        Assert.True(string.IsNullOrEmpty(cut.FindAll("input")[1].GetAttribute("value")));
    }

    private IRenderedComponent<Create> RenderCreate(Action? onSaveClick = null) =>
        Render<Create>(parameters => parameters
            .Add(p => p.Brands, Brands)
            .Add(p => p.Types, Types)
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));

    private static async Task FillForm(IRenderedComponent<Create> cut, string name, string description, string price)
    {
        await cut.FindAll("input")[0].ChangeAsync(name);
        await cut.FindAll("input")[1].ChangeAsync(description);
        await cut.FindAll("input")[2].ChangeAsync(price);
    }

    private static IEnumerable<string> OptionTexts(IRenderedComponent<Create> cut, int selectIndex) =>
        cut.FindAll("select")[selectIndex].QuerySelectorAll("option").Select(option => option.TextContent.Trim());
}
