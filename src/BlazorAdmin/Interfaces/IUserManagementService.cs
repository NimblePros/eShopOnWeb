using System.Threading.Tasks;
using BlazorAdmin.Models;

namespace BlazorAdmin.Interfaces;

public interface IUserManagementService
{
    Task<CreateUserResponseModel> Create(CreateUserRequestModel user);
    Task<GetUserResponseModel> Update(UpdateUserRequestModel user);
    Task Delete(string id);
    Task<GetUserResponseModel> GetById(string id);
    Task<GetUserResponseModel> GetByName(string userName);
    Task<GetUserRolesResponseModel> GetRolesByUserId(string userId);
    Task SaveRolesForUser(SaveRolesForUserRequestModel request);
    Task<UserListResponseModel> List();
}
