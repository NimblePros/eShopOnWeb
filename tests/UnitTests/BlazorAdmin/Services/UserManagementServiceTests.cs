using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.Models;
using BlazorAdmin.Services;
using BlazorShared;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Services;

public class UserManagementServiceTests
{
    [Fact]
    public async Task CreateReturnsNewUserIdGivenPostOfUser()
    {
        var (service, handler) = CreateService("""{"userId":"u-123"}""");

        var result = await service.Create(new CreateUserRequestModel { User = new User { UserName = "bob", Email = "bob@test.com" } });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.test/users", request.Uri);
        using var body = ParseBody(request.Body);
        Assert.Equal("bob", body.RootElement.GetProperty("User").GetProperty("UserName").GetString());
        Assert.Equal("u-123", result.UserId);
    }

    [Fact]
    public async Task DeleteSendsDeleteToUserUrlGivenUserId()
    {
        var (service, handler) = CreateService("");

        await service.Delete("u-1");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("https://api.test/users/u-1", request.Uri);
    }

    [Fact]
    public async Task UpdateReturnsUpdatedUserGivenPutOfUser()
    {
        var (service, handler) = CreateService("""{"user":{"id":"u-1","userName":"bob","email":"new@test.com"}}""");

        var result = await service.Update(new UpdateUserRequestModel { User = new User { Id = "u-1", UserName = "bob", Email = "new@test.com" } });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("https://api.test/users", request.Uri);
        using var body = ParseBody(request.Body);
        Assert.Equal("new@test.com", body.RootElement.GetProperty("User").GetProperty("Email").GetString());
        Assert.Equal("new@test.com", result.User.Email);
    }

    [Fact]
    public async Task GetByIdReturnsUserGivenGetOnUserUrl()
    {
        var (service, handler) = CreateService("""{"user":{"id":"u-1","userName":"bob"}}""");

        var result = await service.GetById("u-1");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/users/u-1", request.Uri);
        Assert.Equal("u-1", result.User.Id);
        Assert.Equal("bob", result.User.UserName);
    }

    [Fact]
    public async Task GetRolesByUserIdReturnsRolesGivenGetOnUserRolesUrl()
    {
        var (service, handler) = CreateService("""{"roles":["Administrators","Product Managers"]}""");

        var result = await service.GetRolesByUserId("u-1");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/users/u-1/roles", request.Uri);
        Assert.Equal(new[] { "Administrators", "Product Managers" }, result.Roles);
    }

    [Fact]
    public async Task GetByNameReturnsUserGivenGetOnUserNameUrl()
    {
        var (service, handler) = CreateService("""{"user":{"id":"u-1","userName":"bob"}}""");

        var result = await service.GetByName("bob");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/users/name/bob", request.Uri);
        Assert.Equal("u-1", result.User.Id);
    }

    [Fact]
    public async Task ListReturnsUsersGivenGetOnUsers()
    {
        var (service, handler) = CreateService("""{"users":[{"id":"u-1","userName":"alice"},{"id":"u-2","userName":"bob"}]}""");

        var result = await service.List();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/users", request.Uri);
        Assert.Equal(new[] { "alice", "bob" }, result.Users.ConvertAll(u => u.UserName));
    }

    [Fact]
    public async Task SaveRolesForUserSendsPutWithRoleChangesGivenUserRolesUrl()
    {
        var (service, handler) = CreateService("");

        await service.SaveRolesForUser(new SaveRolesForUserRequestModel
        {
            UserId = "u-1",
            RolesToAdd = ["Product Managers"],
            RolesToRemove = ["Administrators"],
        });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("https://api.test/users/u-1/roles", request.Uri);
        using var body = ParseBody(request.Body);
        Assert.Equal("Product Managers", Assert.Single(body.RootElement.GetProperty("RolesToAdd").EnumerateArray()).GetString());
        Assert.Equal("Administrators", Assert.Single(body.RootElement.GetProperty("RolesToRemove").EnumerateArray()).GetString());
    }

    private static (UserManagementService Service, RecordingHandler Handler) CreateService(string responseBody)
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, responseBody);
        var options = Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" });
        var httpService = new HttpService(new HttpClient(handler), options, new ToastService());
        return (new UserManagementService(httpService, NullLogger<IUserManagementService>.Instance), handler);
    }

    private static JsonDocument ParseBody(string? json)
    {
        Assert.NotNull(json);
        return JsonDocument.Parse(json);
    }

    private sealed class RecordingHandler(HttpStatusCode statusCode, string responseBody) : HttpMessageHandler
    {
        public List<(HttpMethod Method, string Uri, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method, request.RequestUri!.ToString(), body));
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json"),
            };
        }
    }
}
