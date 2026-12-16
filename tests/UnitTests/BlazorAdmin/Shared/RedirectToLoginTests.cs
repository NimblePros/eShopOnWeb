using BlazorAdmin.Shared;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Shared;

[Collection("BlazorAdmin components")]
public class RedirectToLoginTests : BunitContext
{
    public RedirectToLoginTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
    }

    [Theory]
    [InlineData("", "Identity/Account/Login?returnUrl=%2f")]
    [InlineData("admin", "Identity/Account/Login?returnUrl=%2fadmin")]
    public void ReplacesLocationWithLoginPageReturningToRequestedPageGivenRendered(string requestedPage, string loginUrl)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(requestedPage);
        JSInterop.SetupVoid("location.replace", loginUrl).SetVoidResult();

        Render<RedirectToLogin>();

        var invocation = JSInterop.VerifyInvoke("location.replace");
        Assert.Equal(loginUrl, Assert.Single(invocation.Arguments) as string);
    }
}
