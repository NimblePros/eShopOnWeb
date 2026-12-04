using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.ApplicationCore.Entities;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Web.Interfaces;
using Microsoft.eShopWeb.Web.Pages.Basket;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Pages.Basket;

public class BasketIndexModelTests
{
    private const string UserName = BlazorShared.Authorization.Constants.DemoUsers.DEMO_USER;
    private const int BasketId = 3;
    private const int MugLineId = 7;
    private const int CupLineId = 8;

    private readonly IBasketService _basketService = Substitute.For<IBasketService>();
    private readonly IBasketViewModelService _basketViewModelService = Substitute.For<IBasketViewModelService>();
    private readonly IndexModel _model;

    public BasketIndexModelTests()
    {
        _basketViewModelService.GetOrCreateBasketForUser(UserName).Returns(new BasketViewModel
        {
            Id = BasketId,
            BuyerId = UserName,
            Items =
            [
                new BasketItemViewModel { Id = MugLineId, ProductName = "Mug", Quantity = 1 },
                new BasketItemViewModel { Id = CupLineId, ProductName = "Cup", Quantity = 1 }
            ]
        });
        _model = new IndexModel(_basketService, _basketViewModelService, Substitute.For<IRepository<CatalogItem>>())
        {
            PageContext = new PageContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, UserName) }, "Test"))
                }
            }
        };
    }

    [Fact]
    public async Task ReportsFallbackMessageOnlyForFailedLineGivenQuantityErrorWithoutMessage()
    {
        _model.ModelState.SetModelValue("items[0].Id", "7", "7");
        _model.ModelState.SetModelValue("items[0].Quantity", "abc", "abc");
        _model.ModelState.TryAddModelException("items[0].Quantity", new FormatException());
        _model.ModelState.SetModelValue("items[1].Id", "8", "8");
        _model.ModelState.SetModelValue("items[1].Quantity", "2", "2");

        await _model.OnPostUpdate([]);

        Assert.Equal(IndexModel.InvalidQuantityMessage, _model.QuantityErrors[MugLineId]);
        Assert.False(_model.QuantityErrors.ContainsKey(CupLineId));
        Assert.Equal("abc", _model.PostedQuantities[MugLineId]);
        Assert.Equal("2", _model.PostedQuantities[CupLineId]);
        Assert.Equal(
            new[] { IndexModel.NotSavedMessage, $"Mug: {IndexModel.InvalidQuantityMessage}" },
            SummaryErrors());
        await _basketService.DidNotReceiveWithAnyArgs().SetQuantities(default, default!);
    }

    [Fact]
    public async Task KeepsEmptyPostedQuantityGivenQuantityErrorWithoutAttemptedValue()
    {
        const string requiredMessage = "The Quantity field is required.";
        _model.ModelState.SetModelValue("items[0].Id", "7", "7");
        _model.ModelState.AddModelError("items[0].Quantity", requiredMessage);

        await _model.OnPostUpdate([]);

        Assert.Equal(string.Empty, _model.PostedQuantities[MugLineId]);
        Assert.Equal(requiredMessage, _model.QuantityErrors[MugLineId]);
        Assert.Equal(new[] { IndexModel.NotSavedMessage, $"Mug: {requiredMessage}" }, SummaryErrors());
        await _basketService.DidNotReceiveWithAnyArgs().SetQuantities(default, default!);
    }

    [Fact]
    public async Task ReportsOnlyUpdateFailedGivenInvalidLineIdWithoutQuantityError()
    {
        _model.ModelState.SetModelValue("items[0].Id", "x", "x");
        _model.ModelState.AddModelError("items[0].Id", "The value 'x' is not valid for Id.");
        _model.ModelState.SetModelValue("items[0].Quantity", "2", "2");

        await _model.OnPostUpdate([]);

        Assert.Empty(_model.PostedQuantities);
        Assert.Empty(_model.QuantityErrors);
        Assert.Equal(new[] { IndexModel.UpdateFailedMessage }, SummaryErrors());
        await _basketService.DidNotReceiveWithAnyArgs().SetQuantities(default, default!);
    }

    private IEnumerable<string> SummaryErrors()
    {
        Assert.True(_model.ModelState.TryGetValue(string.Empty, out var summary));
        Assert.NotNull(summary);
        return summary.Errors.Select(e => e.ErrorMessage);
    }
}
