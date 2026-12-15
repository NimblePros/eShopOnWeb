using System.Security.Claims;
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

public class GenerateRecoveryCodesModelTests
{
    private readonly ApplicationUser _user = new() { Id = "user-1", UserName = "jdoe@example.com" };
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly GenerateRecoveryCodesModel _model;

    public GenerateRecoveryCodesModelTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!,
            Substitute.For<IServiceProvider>(), null!);
        _userManager.GetUserAsync(Arg.Any<ClaimsPrincipal>()).Returns(_user);

        var httpContext = new DefaultHttpContext();
        _model = new GenerateRecoveryCodesModel(_userManager, Substitute.For<IAppLogger<GenerateRecoveryCodesModel>>())
        {
            PageContext = new PageContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Substitute.For<ITempDataProvider>())
        };
    }

    [Fact]
    public async Task ReturnsRedirectWithNoRecoveryCodesGivenCodeGenerationFails()
    {
        _user.TwoFactorEnabled = true;
        _userManager.GenerateNewTwoFactorRecoveryCodesAsync(_user, 10)
            .Returns(Task.FromResult<IEnumerable<string>?>(null));

        var result = await _model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./ShowRecoveryCodes", redirect.PageName);
        Assert.Empty(Assert.IsType<string[]>(_model.TempData[ShowRecoveryCodesModel.RecoveryCodesKey]));
    }

    [Fact]
    public async Task ShowsWarningWithoutErrorGivenTwoFactorEnabledOnGet()
    {
        _user.TwoFactorEnabled = true;

        var exception = await Record.ExceptionAsync(() => _model.OnGetAsync());

        Assert.Null(exception);
        await _userManager.DidNotReceiveWithAnyArgs().GenerateNewTwoFactorRecoveryCodesAsync(default!, default);
    }

    [Fact]
    public async Task ThrowsGivenTwoFactorNotEnabledOnGet()
    {
        _user.TwoFactorEnabled = false;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnGetAsync());
    }

    [Fact]
    public async Task ThrowsWithoutGeneratingRecoveryCodesGivenTwoFactorNotEnabledOnPost()
    {
        _user.TwoFactorEnabled = false;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnPostAsync());

        Assert.False(_model.TempData.ContainsKey(ShowRecoveryCodesModel.RecoveryCodesKey));
        await _userManager.DidNotReceiveWithAnyArgs().GenerateNewTwoFactorRecoveryCodesAsync(default!, default);
    }
}
