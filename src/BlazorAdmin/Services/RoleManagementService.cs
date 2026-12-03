using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.Models;
using Microsoft.Extensions.Logging;

namespace BlazorAdmin.Services;

public class RoleManagementService(HttpService httpService, ILogger<RoleManagementService> logger) : IRoleManagementService
{
    public async Task<RoleListResponseModel> List()
    {
        logger.LogInformation("Fetching roles");
        var response = await httpService.HttpGet<RoleListResponseModel>($"roles");
        return response;
    }

    public async Task<CreateRoleResponseModel> Create(CreateRoleRequestModel newRole)
    {
        var response = await httpService.HttpPost<CreateRoleResponseModel>($"roles", newRole);
        return response;
    }

    public async Task<UpdateRoleResponseModel> Edit(Role role)
    {
        return await httpService.HttpPut<UpdateRoleResponseModel>($"roles", role);
    }

    public async Task Delete(string id)
    {
        await httpService.HttpDelete($"roles/{id}");
    }

    public async Task<GetByIdRoleResponseModel> GetById(string id)
    {
        var roleById = await httpService.HttpGet<GetByIdRoleResponseModel>($"roles/{id}");
        return roleById;
    }

    public async Task<GetRoleMembershipResponseModel> GetMembershipByName(string name)
    {
        var roleMembershipByName = await httpService.HttpGet<GetRoleMembershipResponseModel>($"roles/{name}/members");
        return roleMembershipByName;
    }

    public async Task DeleteUserFromRole(string userId, string roleId)
    {
        await httpService.HttpDelete($"roles/{roleId}/members/{userId}");
    }
}
