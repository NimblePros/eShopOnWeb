using System.Threading.Tasks;
using BlazorAdmin.Models;

namespace BlazorAdmin.Interfaces;

public interface IRoleManagementService
{
    Task<CreateRoleResponseModel> Create(CreateRoleRequestModel role);
    Task<UpdateRoleResponseModel> Edit(Role role);
    Task Delete(string id);
    Task DeleteUserFromRole(string userId, string roleId);
    Task<GetByIdRoleResponseModel> GetById(string id);
    Task<GetRoleMembershipResponseModel> GetMembershipByName(string name);
    Task<RoleListResponseModel> List();
}
