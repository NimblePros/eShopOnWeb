using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.Models;
using Microsoft.Extensions.Logging;

namespace BlazorAdmin.Services;

public class UserManagementService(HttpService httpService, ILogger<IUserManagementService> logger) : IUserManagementService
{
    public async Task<CreateUserResponseModel> Create(CreateUserRequestModel user)
    {
        var response = await httpService.HttpPost<CreateUserResponseModel>($"users", user);
        return response;
    }

    public async Task Delete(string userId)
    {
        await httpService.HttpDelete($"users/{userId}");
    }

    public async Task<GetUserResponseModel> Update(UpdateUserRequestModel user)
    {
        return await httpService.HttpPut<GetUserResponseModel>($"users", user);
    }

    public async Task<GetUserResponseModel> GetById(string userId)
    {
        return await httpService.HttpGet<GetUserResponseModel>($"users/{userId}");
    }

    public async Task<GetUserRolesResponseModel> GetRolesByUserId(string userId)
    {
        return await httpService.HttpGet<GetUserRolesResponseModel>($"users/{userId}/roles");
    }


    public async Task<GetUserResponseModel> GetByName(string userName)
    {
        return await httpService.HttpGet<GetUserResponseModel>($"users/name/{userName}");
    }

    public async Task<UserListResponseModel> List()
    {
        logger.LogInformation("Fetching users");
        return await httpService.HttpGet<UserListResponseModel>($"users");
    }

    public async Task SaveRolesForUser(SaveRolesForUserRequestModel request)
    {
        await httpService.HttpPut($"users/{request.UserId}/roles", request);
    }
}
