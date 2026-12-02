using System.Net;
using Xunit;
using static Microsoft.eShopWeb.FunctionalTests.Web.WebPageHelpers;

namespace Microsoft.eShopWeb.FunctionalTests.Web.Pages.Account;

[Collection(WebTestCollection.Name)]
public class ConfirmEmailOnGet(TestApplication factory)
{
    [Fact]
    public async Task ShowsConfirmationGivenValidCode()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = await CreateUserAsync(factory);
        var user = await FindUserAsync(factory, email);
        var code = await UseUserManagerAsync(factory, userManager => userManager.GenerateEmailConfirmationTokenAsync(user));

        var response = await factory.CreateClient().GetAsync(ConfirmEmailUrl(user.Id, code), ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Thank you for confirming your email.", await response.Content.ReadAsStringAsync(ct));
        Assert.True((await FindUserAsync(factory, email)).EmailConfirmed);
    }

    [Fact]
    public async Task ShowsErrorGivenInvalidOrExpiredCode()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = await CreateUserAsync(factory);
        var user = await FindUserAsync(factory, email);

        var response = await factory.CreateClient().GetAsync(ConfirmEmailUrl(user.Id, "not-a-valid-code"), ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Error confirming your email.", await response.Content.ReadAsStringAsync(ct));
        Assert.False((await FindUserAsync(factory, email)).EmailConfirmed);
    }

    private static string ConfirmEmailUrl(string userId, string code) =>
        $"/Identity/Account/ConfirmEmail?userId={Uri.EscapeDataString(userId)}&code={Uri.EscapeDataString(code)}";
}
