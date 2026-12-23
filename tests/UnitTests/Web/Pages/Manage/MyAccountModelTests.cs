using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Interfaces;
using Microsoft.eShopWeb.Web.Pages.Manage;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Pages.Manage;

public class MyAccountModelTests
{
    private readonly ApplicationUser _user = new()
    {
        Id = "user-1",
        UserName = "jdoe@example.com",
        Email = "jdoe@example.com",
        EmailConfirmed = true,
        PhoneNumber = "555-0100"
    };
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailVerificationService _emailVerificationService = Substitute.For<IEmailVerificationService>();
    private readonly MyAccountModel _model;

    public MyAccountModelTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!,
            Substitute.For<IServiceProvider>(), null!);
        _userManager.GetUserAsync(Arg.Any<ClaimsPrincipal>()).Returns(_user);

        _model = new MyAccountModel(_userManager, _emailVerificationService, Substitute.For<IAppLogger<MyAccountModel>>())
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() },
            Email = _user.Email,
            PhoneNumber = _user.PhoneNumber
        };
    }

    [Fact]
    public async Task ReturnsPageWithAccountDetailsWithoutUpdatingGivenInvalidModelState()
    {
        _model.Email = "not-an-email";
        _model.ModelState.AddModelError(nameof(MyAccountModel.Email), "The Email field is not a valid e-mail address.");

        var result = await _model.OnPostAsync();

        Assert.IsType<PageResult>(result);
        Assert.Equal("jdoe@example.com", _model.UserName);
        Assert.True(_model.IsEmailConfirmed);
        Assert.Null(_model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().SetEmailAsync(default!, default);
    }

    [Fact]
    public async Task ReturnsRedirectWithStatusMessageGivenEmailAndPhoneUpdated()
    {
        _model.Email = "new-address@example.com";
        _model.PhoneNumber = "555-0199";
        _userManager.SetEmailAsync(_user, "new-address@example.com").Returns(IdentityResult.Success);
        _userManager.SetPhoneNumberAsync(_user, "555-0199").Returns(IdentityResult.Success);

        var result = await _model.OnPostAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Null(redirect.PageName);
        Assert.Equal("Your profile has been updated", _model.StatusMessage);
        await _userManager.Received(1).SetEmailAsync(_user, "new-address@example.com");
        await _userManager.Received(1).SetPhoneNumberAsync(_user, "555-0199");
    }

    [Fact]
    public async Task ReturnsRedirectWithStatusMessageGivenVerificationEmailSent()
    {
        var urlHelper = Substitute.For<IUrlHelper>();
        _model.Url = urlHelper;
        _model.HttpContext.Request.Scheme = "https";

        var result = await _model.OnPostSendVerificationEmailAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Null(redirect.PageName);
        Assert.Equal("Verification email sent. Please check your email.", _model.StatusMessage);
        await _emailVerificationService.Received(1).SendVerificationEmailAsync(_user, urlHelper, "https");
    }

    [Fact]
    public async Task ReturnsPageWithoutSendingVerificationEmailGivenInvalidModelState()
    {
        _model.ModelState.AddModelError(nameof(MyAccountModel.Email), "The Email field is required.");

        var result = await _model.OnPostSendVerificationEmailAsync();

        Assert.IsType<PageResult>(result);
        Assert.Equal("jdoe@example.com", _model.UserName);
        Assert.True(_model.IsEmailConfirmed);
        Assert.Null(_model.StatusMessage);
        await _emailVerificationService.DidNotReceiveWithAnyArgs().SendVerificationEmailAsync(default!, default!, default!);
    }

    [Fact]
    public async Task ThrowsWithoutUpdatingPhoneOrReportingSuccessGivenEmailChangeFails()
    {
        _model.Email = "new@example.com";
        _model.PhoneNumber = "555-0199";
        _userManager.SetEmailAsync(_user, "new@example.com").Returns(IdentityResult.Failed(
            new IdentityError { Code = "ConcurrencyFailure", Description = "Optimistic concurrency failure, object has been modified." }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnPostAsync());

        Assert.Null(_model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().SetPhoneNumberAsync(default!, default);
    }

    [Fact]
    public async Task ThrowsWithoutReportingSuccessGivenPhoneChangeFails()
    {
        _model.PhoneNumber = "555-0199";
        _userManager.SetPhoneNumberAsync(_user, "555-0199").Returns(IdentityResult.Failed(
            new IdentityError { Code = "ConcurrencyFailure", Description = "Optimistic concurrency failure, object has been modified." }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnPostAsync());

        Assert.Null(_model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().SetEmailAsync(default!, default);
    }
}
