using System;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.UserManagementEndpoints.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PublicApiIntegrationTests.Helpers;

namespace PublicApiIntegrationTests.UserManagementEndpoints;

[TestClass]
public class DeleteUserEndpointTest
{
    [TestMethod]
    public async Task ReturnsNotFoundGivenInvalidIdAndAdminUserToken()
    {
        var client = HttpClientHelper.GetAdminClient();
        var response = await client.DeleteAsync("api/users/0");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task ReturnsForbiddenGivenProductManagerToken()
    {
        var client = HttpClientHelper.GetProductManagerClient();

        var response = await client.DeleteAsync("api/users/0");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task ReturnsForbiddenGivenNormalUserToken()
    {
        var client = HttpClientHelper.GetNormalUserClient();

        var response = await client.DeleteAsync("api/users/0");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task ReturnsBadRequestTryingToDeleteAdminUser()
    {
        var client = HttpClientHelper.GetAdminClient();
        var userName = "admin@eshop.test";
        var response = await client.GetAsync($"api/users/name/{userName}");

        var adminUserResponse = await response.Content.ReadAsStringAsync();
        var adminUser = adminUserResponse.FromJson<GetUserResponse>();
        var deleteResponse = await client.DeleteAsync($"api/users/{adminUser!.User!.Id}");

        Assert.AreEqual(HttpStatusCode.BadRequest, deleteResponse.StatusCode);
        // Same problem-response shape as the Identity-failure 400s, so clients can read one format.
        using var json = JsonDocument.Parse(await deleteResponse.Content.ReadAsStringAsync());
        var userIdErrors = json.RootElement.GetProperty("errors").EnumerateObject()
            .Single(e => string.Equals(e.Name, "userId", StringComparison.OrdinalIgnoreCase))
            .Value.EnumerateArray().Select(e => e.GetString());
        CollectionAssert.Contains(userIdErrors.ToList(), "The default admin user cannot be deleted.");
    }

    [TestMethod]
    public async Task DeletesUserGivenAdminUserToken()
    {
        var user = new ApplicationUser { UserName = $"deletable-{Guid.NewGuid():N}@eshop.test" };
        using (var scope = ProgramTest.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.IsTrue((await userManager.CreateAsync(user)).Succeeded);
        }
        var client = HttpClientHelper.GetAdminClient();

        var response = await client.DeleteAsync($"api/users/{user.Id}");

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        using (var scope = ProgramTest.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.IsNull(await userManager.FindByIdAsync(user.Id));
        }
    }
}
