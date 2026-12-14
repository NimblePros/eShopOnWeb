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

public class ChangePasswordModelTests
{
    private readonly ApplicationUser _user = new() { Id = "user-1", UserName = "jdoe@example.com" };
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ChangePasswordModel _model;

    public ChangePasswordModelTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!,
            Substitute.For<IServiceProvider>(), null!);
        _userManager.GetUserAsync(Arg.Any<ClaimsPrincipal>()).Returns(_user);
        _signInManager = Substitute.For<SignInManager<ApplicationUser>>(
            _userManager, Substitute.For<IHttpContextAccessor>(),
            Substitute.For<IUserClaimsPrincipalFactory<ApplicationUser>>(), null!, null!, null!, null!);

        _model = new ChangePasswordModel(_userManager, _signInManager, Substitute.For<IAppLogger<ChangePasswordModel>>())
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() },
            OldPassword = "Old-Pass1",
            NewPassword = "New-Pass1",
            ConfirmPassword = "New-Pass1"
        };
    }

    [Fact]
    public async Task ReturnsPageWithoutChangingPasswordGivenInvalidModelState()
    {
        _model.ModelState.AddModelError(nameof(ChangePasswordModel.ConfirmPassword), "The new password and confirmation password do not match.");

        var result = await _model.OnPostAsync();

        Assert.IsType<PageResult>(result);
        Assert.Null(_model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().ChangePasswordAsync(default!, default!, default!);
    }

    [Fact]
    public async Task ReturnsPageWithIdentityErrorsGivenCurrentPasswordWrong()
    {
        _userManager.ChangePasswordAsync(_user, "Old-Pass1", "New-Pass1").Returns(IdentityResult.Failed(
            new IdentityError { Code = "PasswordMismatch", Description = "Incorrect password." }));

        var result = await _model.OnPostAsync();

        Assert.IsType<PageResult>(result);
        Assert.Contains(_model.ModelState[string.Empty]!.Errors, e => e.ErrorMessage == "Incorrect password.");
        Assert.Null(_model.StatusMessage);
        await _signInManager.DidNotReceiveWithAnyArgs().SignInAsync(default!, false);
    }

    [Fact]
    public async Task ReturnsRedirectWithStatusMessageGivenPasswordChanged()
    {
        _userManager.ChangePasswordAsync(_user, "Old-Pass1", "New-Pass1").Returns(IdentityResult.Success);

        var result = await _model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Null(redirect.PageName);
        Assert.Equal("Your password has been changed.", _model.StatusMessage);
        await _signInManager.Received(1).SignInAsync(Arg.Is(_user), Arg.Is(false), Arg.Any<string?>());
    }
}
