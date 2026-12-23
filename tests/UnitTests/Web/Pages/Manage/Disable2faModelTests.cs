using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Pages.Manage;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Pages.Manage;

public class Disable2faModelTests
{
    private readonly ApplicationUser _user = new() { Id = "user-1", UserName = "jdoe@example.com" };
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly Disable2faModel _model;

    public Disable2faModelTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!,
            Substitute.For<IServiceProvider>(), null!);
        _userManager.GetUserAsync(Arg.Any<ClaimsPrincipal>()).Returns(_user);

        _model = new Disable2faModel(_userManager, Substitute.For<IAppLogger<Disable2faModel>>())
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact]
    public async Task ThrowsGivenTwoFactorNotEnabledOnGet()
    {
        _user.TwoFactorEnabled = false;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnGetAsync());
    }

    [Fact]
    public async Task ShowsWarningWithoutErrorGivenTwoFactorEnabledOnGet()
    {
        _user.TwoFactorEnabled = true;

        var exception = await Record.ExceptionAsync(() => _model.OnGetAsync());

        Assert.Null(exception);
        await _userManager.DidNotReceiveWithAnyArgs().SetTwoFactorEnabledAsync(default!, default);
    }

    [Fact]
    public async Task ReturnsRedirectToTwoFactorPageGivenTwoFactorDisabled()
    {
        _user.TwoFactorEnabled = true;
        _userManager.SetTwoFactorEnabledAsync(_user, false).Returns(IdentityResult.Success);

        var result = await _model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./TwoFactorAuthentication", redirect.PageName);
        await _userManager.Received(1).SetTwoFactorEnabledAsync(_user, false);
    }

    [Fact]
    public async Task ThrowsInsteadOfRedirectingGivenDisablingTwoFactorFails()
    {
        _user.TwoFactorEnabled = true;
        _userManager.SetTwoFactorEnabledAsync(_user, false).Returns(IdentityResult.Failed(
            new IdentityError { Code = "ConcurrencyFailure", Description = "Optimistic concurrency failure, object has been modified." }));

        // A failed disable must not send the user back to the 2FA page as if 2FA were off.
        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnPostAsync());
    }
}
