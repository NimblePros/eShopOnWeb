using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Areas.Identity.Pages.Account;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Areas.Identity.Pages.Account;

public class ConfirmEmailModelTests
{
    private const string UserId = "user-1";
    private const string Code = "confirmation-code";

    private readonly UserManager<ApplicationUser> _userManager = Substitute.For<UserManager<ApplicationUser>>(
        Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);

    [Theory]
    [InlineData(null, Code)]
    [InlineData(UserId, null)]
    public async Task ReturnsRedirectToIndexGivenMissingUserIdOrCode(string? userId, string? code)
    {
        var model = new ConfirmEmailModel(_userManager);

        var result = await model.OnGetAsync(userId!, code!);

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Index", redirect.PageName);
        await _userManager.DidNotReceiveWithAnyArgs().ConfirmEmailAsync(default!, default!);
    }

    [Fact]
    public async Task ReturnsNotFoundGivenUnknownUserId()
    {
        _userManager.FindByIdAsync(UserId).Returns((ApplicationUser?)null);
        var model = new ConfirmEmailModel(_userManager);

        var result = await model.OnGetAsync(UserId, Code);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task ReturnsPageGivenValidCode()
    {
        var user = new ApplicationUser { Id = UserId };
        _userManager.FindByIdAsync(UserId).Returns(user);
        _userManager.ConfirmEmailAsync(user, Code).Returns(IdentityResult.Success);
        var model = new ConfirmEmailModel(_userManager)
        {
            PageContext = new PageContext()
        };

        var result = await model.OnGetAsync(UserId, Code);

        Assert.IsType<PageResult>(result);
        await _userManager.Received(1).ConfirmEmailAsync(user, Code);
    }
}
