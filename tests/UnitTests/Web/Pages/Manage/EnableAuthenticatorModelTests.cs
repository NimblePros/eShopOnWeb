using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Pages.Manage;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Pages.Manage;

public class EnableAuthenticatorModelTests
{
    private const string AuthenticatorKey = "ABCDEFGHIJKLMNOPQR";

    private readonly ApplicationUser _user = new() { Id = "user-1", UserName = "jdoe@example.com", Email = "jdoe@example.com" };
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly EnableAuthenticatorModel _model;

    public EnableAuthenticatorModelTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!,
            Substitute.For<IServiceProvider>(), null!);
        _userManager.GetUserAsync(Arg.Any<ClaimsPrincipal>()).Returns(_user);
        _userManager.GetAuthenticatorKeyAsync(_user).Returns(AuthenticatorKey);

        var httpContext = new DefaultHttpContext();
        _model = new EnableAuthenticatorModel(_userManager, Substitute.For<IAppLogger<EnableAuthenticatorModel>>(), UrlEncoder.Default)
        {
            PageContext = new PageContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Substitute.For<ITempDataProvider>())
        };
    }

    [Fact]
    public async Task ReturnsPageWithFormattedKeyAndQrCodeUriGivenInvalidModelState()
    {
        _model.Code = "12";
        _model.ModelState.AddModelError(nameof(EnableAuthenticatorModel.Code), "The Verification Code must be at least 6 and at max 7 characters long.");

        var result = await _model.OnPostAsync();

        Assert.IsType<PageResult>(result);
        Assert.Equal("abcd efgh ijkl mnop qr", _model.SharedKey);
        Assert.Equal("otpauth://totp/eShopOnWeb:jdoe@example.com?secret=ABCDEFGHIJKLMNOPQR&issuer=eShopOnWeb&digits=6",
            _model.AuthenticatorUri);
        await _userManager.DidNotReceiveWithAnyArgs().VerifyTwoFactorTokenAsync(default!, default!, default!);
    }

    [Fact]
    public async Task ReturnsRedirectWithNoRecoveryCodesGivenCodeGenerationFails()
    {
        _model.Code = "123 456";
        _userManager.VerifyTwoFactorTokenAsync(Arg.Is(_user), Arg.Any<string>(), Arg.Is("123456")).Returns(true);
        _userManager.SetTwoFactorEnabledAsync(_user, true).Returns(IdentityResult.Success);
        _userManager.GenerateNewTwoFactorRecoveryCodesAsync(_user, 10)
            .Returns(Task.FromResult<IEnumerable<string>?>(null));

        var result = await _model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./ShowRecoveryCodes", redirect.PageName);
        Assert.Empty(Assert.IsType<string[]>(_model.TempData[ShowRecoveryCodesModel.RecoveryCodesKey]));
    }
}
