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

public class ResetAuthenticatorModelTests
{
    [Fact]
    public async Task ReturnsRedirectToEnableAuthenticatorAfterDisablingTwoFactorAndResettingKey()
    {
        var user = new ApplicationUser { Id = "user-1", UserName = "jdoe@example.com", TwoFactorEnabled = true };
        var userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!,
            Substitute.For<IServiceProvider>(), null!);
        userManager.GetUserAsync(Arg.Any<ClaimsPrincipal>()).Returns(user);
        userManager.SetTwoFactorEnabledAsync(user, false).Returns(IdentityResult.Success);
        userManager.ResetAuthenticatorKeyAsync(user).Returns(IdentityResult.Success);
        var model = new ResetAuthenticatorModel(userManager, Substitute.For<IAppLogger<ResetAuthenticatorModel>>())
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() }
        };

        var result = await model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./EnableAuthenticator", redirect.PageName);
        Received.InOrder(() =>
        {
            userManager.SetTwoFactorEnabledAsync(user, false);
            userManager.ResetAuthenticatorKeyAsync(user);
        });
    }
}
