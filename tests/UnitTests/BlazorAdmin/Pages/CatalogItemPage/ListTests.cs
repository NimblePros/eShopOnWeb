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
public class ListTests : BunitContext
{
    private readonly ICatalogItemService _catalogItemService = Substitute.For<ICatalogItemService>();
    private readonly ICatalogLookupDataService<CatalogBrand> _brandService = Substitute.For<ICatalogLookupDataService<CatalogBrand>>();
    private readonly ICatalogLookupDataService<CatalogType> _typeService = Substitute.For<ICatalogLookupDataService<CatalogType>>();
    private readonly CatalogItem _mug = Item(1, "Mug", "Ceramic mug", "Contoso", "Kitchen");
    private readonly CatalogItem _sweatshirt = Item(2, "Sweatshirt", "Cotton sweatshirt", "Fabrikam", "Apparel");

    public ListTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        _brandService.List().Returns(new List<CatalogBrand>
        {
            new CatalogBrand { Id = 1, Name = "Contoso" },
            new CatalogBrand { Id = 2, Name = "Fabrikam" },
        });
        _typeService.List().Returns(new List<CatalogType>
        {
            new CatalogType { Id = 1, Name = "Kitchen" },
            new CatalogType { Id = 2, Name = "Apparel" },
        });
        _catalogItemService.List().Returns(new List<CatalogItem> { _mug, _sweatshirt });
        _catalogItemService.GetById(1).Returns(_mug);
        _catalogItemService.GetById(2).Returns(_sweatshirt);
        Services.AddSingleton(_catalogItemService);
        Services.AddSingleton(_brandService);
        Services.AddSingleton(_typeService);
    }

    [Fact]
    public void ShowsCatalogItemsAndLookupChoicesGivenFirstRender()
    {
        var cut = RenderLoadedList();

        Assert.Equal(new[] { "Kitchen", "Contoso", "1", "Mug", "Ceramic mug", "12" }, CellTexts(cut, 0));
        Assert.Equal(new[] { "Apparel", "Fabrikam", "2", "Sweatshirt", "Cotton sweatshirt", "12" }, CellTexts(cut, 1));
        var create = cut.FindComponent<Create>();
        Assert.Equal(new[] { "Contoso", "Fabrikam" }, OptionTexts(create, 0));
        Assert.Equal(new[] { "Kitchen", "Apparel" }, OptionTexts(create, 1));
        _ = _catalogItemService.Received(1).List();
    }

    [Fact]
    public async Task OpensDetailsDialogForClickedItemGivenRowClicked()
    {
        var cut = RenderLoadedList();

        await cut.FindAll("tbody tr")[1].ClickAsync(new MouseEventArgs());

        var details = cut.FindComponent<Details>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(details)));
        Assert.Equal("Details Sweatshirt", details.Find("h5").TextContent.Trim());
    }

    [Fact]
    public async Task OpensOnlyEditDialogForClickedItemGivenRowEditClicked()
    {
        var cut = RenderLoadedList();
        var editButton = RowButton(cut, 0, "Edit");
        // A click on the row opens Details. Under bUnit this click never reaches the row's handler,
        // with or without stopPropagation on the button, so the attribute itself is asserted as well.
        Assert.True(editButton.HasAttribute("blazor:onclick:stoppropagation"));

        await editButton.ClickAsync(new MouseEventArgs());

        var edit = cut.FindComponent<Edit>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(edit)));
        Assert.Equal("Mug", edit.FindAll("input")[0].GetAttribute("value"));
        Assert.True(IsDialogHidden(cut.FindComponent<Details>()));
    }

    [Fact]
    public async Task OpensEditDialogForSameItemGivenEditClickedInDetailsDialog()
    {
        var cut = RenderLoadedList();
        await cut.FindAll("tbody tr")[0].ClickAsync(new MouseEventArgs());
        var details = cut.FindComponent<Details>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(details)));

        await Button(details, "Edit").ClickAsync(new MouseEventArgs());

        var edit = cut.FindComponent<Edit>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(edit)));
        Assert.Equal("Edit Mug", edit.Find("h5").TextContent.Trim());
        Assert.True(IsDialogHidden(details));
    }

    [Fact]
    public async Task RemovesDeletedItemFromListGivenDeleteConfirmed()
    {
        _catalogItemService.List().Returns(
            new List<CatalogItem> { _mug, _sweatshirt },
            new List<CatalogItem> { _sweatshirt });
        var cut = RenderLoadedList();
        await RowButton(cut, 0, "Delete").ClickAsync(new MouseEventArgs());
        var delete = cut.FindComponent<Delete>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(delete)));

        await Button(delete, "Delete").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr")));
        Assert.Equal("Sweatshirt", CellTexts(cut, 0)[3]);
        _ = _catalogItemService.Received(1).Delete(1);
        Assert.True(IsDialogHidden(delete));
    }

    [Fact]
    public async Task AddsCreatedItemToListGivenCreateSubmitted()
    {
        var cap = Item(3, "Cap", "Baseball cap", "Contoso", "Apparel");
        _catalogItemService.List().Returns(
            new List<CatalogItem> { _mug, _sweatshirt },
            new List<CatalogItem> { _mug, _sweatshirt, cap });
        _catalogItemService.Create(Arg.Any<CreateCatalogItemRequest>()).Returns(cap);
        var cut = RenderLoadedList();
        await Button(cut, "Create New").ClickAsync(new MouseEventArgs());
        var create = cut.FindComponent<Create>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(create)));

        await create.FindAll("input")[0].ChangeAsync("Cap");
        await create.FindAll("input")[1].ChangeAsync("Baseball cap");
        await create.FindAll("input")[2].ChangeAsync("12");
        await create.Find("form").SubmitAsync(EventArgs.Empty);

        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll("tbody tr").Count));
        Assert.Equal("Cap", CellTexts(cut, 2)[3]);
        Assert.True(IsDialogHidden(create));
    }

    private IRenderedComponent<List> RenderLoadedList()
    {
        var cut = Render<List>();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("tbody tr").Count));
        return cut;
    }

    private static CatalogItem Item(int id, string name, string description, string brand, string type) => new()
    {
        Id = id,
        Name = name,
        Description = description,
        CatalogBrand = brand,
        CatalogType = type,
        Price = 12m,
        PictureUri = $"https://localhost/images/{id}.png",
    };

    // Text of the Item Type, Brand, Id, Name, Description and Price cells of a row.
    private static string[] CellTexts(IRenderedComponent<List> cut, int row) =>
        cut.FindAll("tbody tr")[row].QuerySelectorAll("td").Skip(1).Take(6).Select(cell => cell.TextContent.Trim()).ToArray();

    private static IEnumerable<string> OptionTexts(IRenderedComponent<Create> create, int selectIndex) =>
        create.FindAll("select")[selectIndex].QuerySelectorAll("option").Select(option => option.TextContent.Trim());

    private static AngleSharp.Dom.IElement RowButton(IRenderedComponent<List> cut, int row, string text) =>
        cut.FindAll("tbody tr")[row].QuerySelectorAll("button").Single(button => button.TextContent.Trim() == text);
}
