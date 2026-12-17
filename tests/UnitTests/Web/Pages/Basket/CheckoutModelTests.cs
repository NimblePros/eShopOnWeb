using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Web.Interfaces;
using Microsoft.eShopWeb.Web.Pages.Basket;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Pages.Basket;

public class CheckoutModelTests
{
    private const string UserName = BlazorShared.Authorization.Constants.DemoUsers.DEMO_USER;
    private const int BasketId = 3;

    private readonly IBasketService _basketService = Substitute.For<IBasketService>();
    private readonly IBasketViewModelService _basketViewModelService = Substitute.For<IBasketViewModelService>();
    private readonly IOrderService _orderService = Substitute.For<IOrderService>();
    private readonly CheckoutModel _model;

    public CheckoutModelTests()
    {
        _basketViewModelService.GetOrCreateBasketForUser(UserName)
            .Returns(new BasketViewModel { Id = BasketId, BuyerId = UserName });
        _model = new CheckoutModel(_basketService, _basketViewModelService, _orderService,
            Substitute.For<IAppLogger<CheckoutModel>>())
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
    public async Task ReturnsBadRequestAndPlacesNoOrderGivenInvalidQuantities()
    {
        _model.ModelState.SetModelValue("items[0].Quantity", "abc", "abc");
        _model.ModelState.AddModelError("items[0].Quantity", "The value 'abc' is not valid for Quantity.");

        var result = await _model.OnPost([new BasketItemViewModel { Id = 1, Quantity = 0 }]);

        Assert.IsType<BadRequestResult>(result);
        Assert.Equal(BasketId, _model.BasketModel.Id);
        await _basketService.DidNotReceiveWithAnyArgs().SetQuantities(default, default!);
        await _orderService.DidNotReceiveWithAnyArgs().CreateOrderAsync(default, default!);
        await _basketService.DidNotReceiveWithAnyArgs().DeleteBasketAsync(default);
    }

    [Fact]
    public async Task PlacesOrderForUserBasketAndRedirectsToSuccessGivenValidQuantities()
    {
        var result = await _model.OnPost([new BasketItemViewModel { Id = 11, Quantity = 2 }]);

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("Success", redirect.PageName);
        await _basketService.Received(1).SetQuantities(BasketId,
            Arg.Is<Dictionary<string, int>>(q => q.Count == 1 && q["11"] == 2));
        await _orderService.Received(1).CreateOrderAsync(BasketId, Arg.Any<Address>());
        await _basketService.Received(1).DeleteBasketAsync(BasketId);
    }
}
