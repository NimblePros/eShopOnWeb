using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.ApplicationCore;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.UserManagementEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.UserManagementEndpoints;

public class DeleteUserEndpointTests
{
    private readonly UserManager<ApplicationUser> _userManager = IdentityFakes.UserManager();

    [Fact]
    public async Task ReturnsNotFoundWhenUserDoesNotExist()
    {
        _userManager.FindByIdAsync("missing").Returns((ApplicationUser?)null);
        var endpoint = Factory.Create<DeleteUserEndpoint>(_userManager);

        var result = await endpoint.ExecuteAsync(new DeleteUserRequest("missing"), CancellationToken.None);

        Assert.IsType<NotFound>(result.Result);
        await _userManager.DidNotReceive().DeleteAsync(Arg.Any<ApplicationUser>());
    }

    [Fact]
    public async Task RejectsDefaultAdminWithoutDeletingIt()
    {
        var admin = ArrangeUser(AuthorizationConstants.DEFAULT_ADMIN_USERNAME);
        var endpoint = Factory.Create<DeleteUserEndpoint>(_userManager);

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => endpoint.ExecuteAsync(new DeleteUserRequest(admin.Id), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(DeleteUserRequest.UserId), failure.PropertyName);
        Assert.Equal("The default admin user cannot be deleted.", failure.ErrorMessage);
        await _userManager.DidNotReceive().DeleteAsync(Arg.Any<ApplicationUser>());
    }

    [Fact]
    public async Task ReturnsNoContentWhenDeleteSucceeds()
    {
        var user = ArrangeUser("someone@eshop.test");
        _userManager.DeleteAsync(user).Returns(IdentityResult.Success);
        var endpoint = Factory.Create<DeleteUserEndpoint>(_userManager);

        var result = await endpoint.ExecuteAsync(new DeleteUserRequest(user.Id), CancellationToken.None);

        Assert.IsType<NoContent>(result.Result);
        await _userManager.Received(1).DeleteAsync(user);
    }

    [Fact]
    public async Task ReportsIdentityErrorsWhenDeleteFails()
    {
        var user = ArrangeUser("someone@eshop.test");
        _userManager.DeleteAsync(user).Returns(IdentityFakes.Failed("ConcurrencyFailure", "Optimistic concurrency failure."));
        var endpoint = Factory.Create<DeleteUserEndpoint>(_userManager);

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => endpoint.ExecuteAsync(new DeleteUserRequest(user.Id), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(DeleteUserRequest.UserId), failure.PropertyName);
        Assert.Equal("Optimistic concurrency failure.", failure.ErrorMessage);
        Assert.Equal("ConcurrencyFailure", failure.ErrorCode);
    }

    private ApplicationUser ArrangeUser(string userName)
    {
        var user = new ApplicationUser { Id = "user-id", UserName = userName };
        _userManager.FindByIdAsync(user.Id).Returns(user);
        return user;
    }
}
