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

public class SetPasswordModelTests
{
    private readonly ApplicationUser _user = new() { Id = "user-1", UserName = "jdoe@example.com" };
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly SetPasswordModel _model;

    public SetPasswordModelTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!,
            Substitute.For<IServiceProvider>(), null!);
        _userManager.GetUserAsync(Arg.Any<ClaimsPrincipal>()).Returns(_user);
        _signInManager = Substitute.For<SignInManager<ApplicationUser>>(
            _userManager, Substitute.For<IHttpContextAccessor>(),
            Substitute.For<IUserClaimsPrincipalFactory<ApplicationUser>>(), null!, null!, null!, null!);

        _model = new SetPasswordModel(_userManager, _signInManager, Substitute.For<IAppLogger<SetPasswordModel>>())
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() },
            NewPassword = "New-Pass1",
            ConfirmPassword = "New-Pass1"
        };
    }

    [Fact]
    public async Task ReturnsPageWithoutSettingPasswordGivenInvalidModelState()
    {
        _model.ModelState.AddModelError(nameof(SetPasswordModel.NewPassword), "The New password field is required.");

        var result = await _model.OnPostAsync();

        Assert.IsType<PageResult>(result);
        Assert.Null(_model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().AddPasswordAsync(default!, default!);
    }

    [Fact]
    public async Task ReturnsRedirectToChangePasswordWithStatusMessageGivenPasswordSet()
    {
        _userManager.AddPasswordAsync(_user, "New-Pass1").Returns(IdentityResult.Success);

        var result = await _model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./ChangePassword", redirect.PageName);
        Assert.Equal("Your password has been set.", _model.StatusMessage);
        await _signInManager.Received(1).SignInAsync(Arg.Is(_user), Arg.Is(false), Arg.Any<string?>());
    }

    [Fact]
    public async Task ReturnsPageWithIdentityErrorsGivenPasswordRejected()
    {
        _userManager.AddPasswordAsync(_user, "New-Pass1").Returns(IdentityResult.Failed(
            new IdentityError { Code = "PasswordRequiresUpper", Description = "Passwords must have at least one uppercase ('A'-'Z')." }));

        var result = await _model.OnPostAsync();

        Assert.IsType<PageResult>(result);
        Assert.False(_model.ModelState.IsValid);
        Assert.Contains(_model.ModelState[string.Empty]!.Errors,
            e => e.ErrorMessage == "Passwords must have at least one uppercase ('A'-'Z').");
        Assert.Null(_model.StatusMessage);
        await _signInManager.DidNotReceiveWithAnyArgs().SignInAsync(default!, false);
    }
}
