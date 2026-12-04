using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Areas.Identity.Pages.Account;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Areas.Identity.Pages.Account;

public class RegisterModelTests
{
    private const string Email = "throwaway@example.test";
    private const string Password = "Pass@word1";
    private const string CallbackUrl = "https://localhost/Identity/Account/ConfirmEmail?userId=1&code=abc";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly IUrlHelper _url = Substitute.For<IUrlHelper>();
    private readonly DefaultHttpContext _httpContext = new();

    public RegisterModelTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        var contextAccessor = Substitute.For<IHttpContextAccessor>();
        contextAccessor.HttpContext.Returns(_httpContext);
        _signInManager = Substitute.For<SignInManager<ApplicationUser>>(
            _userManager, contextAccessor, Substitute.For<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            null!, null!, null!, null!);

        _httpContext.Request.Scheme = "https";
        _url.Content("~/").Returns("/");
        _url.ActionContext.Returns(new ActionContext(_httpContext, new RouteData(), new ActionDescriptor()));
        _url.RouteUrl(Arg.Any<UrlRouteContext>()).Returns(CallbackUrl);
    }

    [Fact]
    public async Task ReturnsLocalRedirectAndSendsConfirmationEmailGivenNewUser()
    {
        _userManager.CreateAsync(Arg.Any<ApplicationUser>(), Password).Returns(IdentityResult.Success);
        _userManager.GenerateEmailConfirmationTokenAsync(Arg.Any<ApplicationUser>()).Returns("abc");
        var model = CreateModel();

        var result = await model.OnPostAsync("/basket");

        var redirect = Assert.IsType<LocalRedirectResult>(result);
        Assert.Equal("/basket", redirect.Url);
        await _emailSender.Received(1).SendEmailAsync(
            Email, "Confirm your email", Arg.Is<string>(body => body.Contains("https://localhost/Identity/Account/ConfirmEmail")));
        await _signInManager.Received(1).SignInAsync(
            Arg.Is<ApplicationUser>(u => u.UserName == Email && u.Email == Email), false, Arg.Any<string?>());
    }

    [Fact]
    public async Task ReturnsLocalRedirectToRootGivenNoReturnUrl()
    {
        _userManager.CreateAsync(Arg.Any<ApplicationUser>(), Password).Returns(IdentityResult.Success);
        _userManager.GenerateEmailConfirmationTokenAsync(Arg.Any<ApplicationUser>()).Returns("abc");
        var model = CreateModel();

        var result = await model.OnPostAsync();

        var redirect = Assert.IsType<LocalRedirectResult>(result);
        Assert.Equal("/", redirect.Url);
    }

    [Fact]
    public async Task ReturnsPageWithErrorsGivenDuplicateUser()
    {
        _userManager.CreateAsync(Arg.Any<ApplicationUser>(), Password).Returns(IdentityResult.Failed(
            new IdentityError { Code = "DuplicateUserName", Description = $"Username '{Email}' is already taken." }));
        var model = CreateModel();

        var result = await model.OnPostAsync("/basket");

        Assert.IsType<PageResult>(result);
        Assert.False(model.ModelState.IsValid);
        var error = Assert.Single(model.ModelState[string.Empty]!.Errors);
        Assert.Equal($"Username '{Email}' is already taken.", error.ErrorMessage);
        await _signInManager.DidNotReceiveWithAnyArgs().SignInAsync(default!, false);
        await _emailSender.DidNotReceiveWithAnyArgs().SendEmailAsync(default!, default!, default!);
    }

    [Fact]
    public async Task ReturnsPageWithoutCreatingUserGivenInvalidModelState()
    {
        var model = CreateModel();
        model.ModelState.AddModelError(nameof(RegisterModel.InputModel.Password), "Required");

        var result = await model.OnPostAsync("/basket");

        Assert.IsType<PageResult>(result);
        await _userManager.DidNotReceiveWithAnyArgs().CreateAsync(default!, default!);
    }

    private RegisterModel CreateModel()
    {
        return new RegisterModel(_userManager, _signInManager, NullLogger<RegisterModel>.Instance, _emailSender)
        {
            Input = new RegisterModel.InputModel { Email = Email, Password = Password, ConfirmPassword = Password },
            PageContext = new PageContext { HttpContext = _httpContext },
            Url = _url
        };
    }
}
