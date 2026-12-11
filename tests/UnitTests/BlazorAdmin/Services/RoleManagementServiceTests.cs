using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BlazorAdmin.Models;
using BlazorAdmin.Services;
using BlazorShared;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Services;

public class RoleManagementServiceTests
{
    [Fact]
    public async Task ListReturnsRolesGivenGetOnRoles()
    {
        var (service, handler) = CreateService("""{"roles":[{"id":"1","name":"Administrators"},{"id":"2","name":"Product Managers"}]}""");

        var result = await service.List();

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/roles", request.Uri);
        Assert.Equal(new[] { "Administrators", "Product Managers" }, result.Roles.ConvertAll(r => r.Name));
    }

    [Fact]
    public async Task CreateReturnsCreatedRoleGivenPostOfNewRole()
    {
        var (service, handler) = CreateService("""{"role":{"id":"7","name":"Editors"}}""");

        var result = await service.Create(new CreateRoleRequestModel { Name = "Editors" });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.test/roles", request.Uri);
        Assert.Equal("Editors", ReadProperty(request.Body, "Name"));
        Assert.Equal("7", result.Role.Id);
        Assert.Equal("Editors", result.Role.Name);
    }

    [Fact]
    public async Task EditReturnsUpdatedRoleGivenPutOfRole()
    {
        var (service, handler) = CreateService("""{"role":{"id":"7","name":"Reviewers"}}""");

        var result = await service.Edit(new Role { Id = "7", Name = "Reviewers" });

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal("https://api.test/roles", request.Uri);
        Assert.Equal("7", ReadProperty(request.Body, "Id"));
        Assert.Equal("Reviewers", ReadProperty(request.Body, "Name"));
        Assert.Equal("Reviewers", result.Role.Name);
    }

    [Fact]
    public async Task DeleteSendsDeleteToRoleUrlGivenRoleId()
    {
        var (service, handler) = CreateService("");

        await service.Delete("42");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("https://api.test/roles/42", request.Uri);
    }

    [Fact]
    public async Task GetByIdReturnsRoleGivenGetOnRoleUrl()
    {
        var (service, handler) = CreateService("""{"role":{"id":"42","name":"Administrators"}}""");

        var result = await service.GetById("42");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/roles/42", request.Uri);
        Assert.Equal("42", result.Role.Id);
        Assert.Equal("Administrators", result.Role.Name);
    }

    [Fact]
    public async Task GetMembershipByNameReturnsMembersGivenGetOnRoleMembersUrl()
    {
        var (service, handler) = CreateService("""{"roleId":"42","roleMembers":[{"userName":"admin@microsoft.com","id":"u1"}]}""");

        var result = await service.GetMembershipByName("Administrators");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test/roles/Administrators/members", request.Uri);
        Assert.Equal("42", result.RoleId);
        var member = Assert.Single(result.RoleMembers);
        Assert.Equal("admin@microsoft.com", member.UserName);
        Assert.Equal("u1", member.Id);
    }

    [Fact]
    public async Task DeleteUserFromRoleSendsDeleteToRoleMemberUrlGivenUserAndRoleIds()
    {
        var (service, handler) = CreateService("");

        await service.DeleteUserFromRole("user-1", "role-9");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("https://api.test/roles/role-9/members/user-1", request.Uri);
    }

    private static (RoleManagementService Service, RecordingHandler Handler) CreateService(string responseBody)
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, responseBody);
        var options = Options.Create(new BaseUrlConfiguration { ApiBase = "https://api.test/" });
        var httpService = new HttpService(new HttpClient(handler), options, new ToastService());
        return (new RoleManagementService(httpService, NullLogger<RoleManagementService>.Instance), handler);
    }

    private static string? ReadProperty(string? json, string name)
    {
        Assert.NotNull(json);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty(name).GetString();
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
