using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Microsoft.eShopWeb.Infrastructure.Identity;

namespace Microsoft.eShopWeb.PublicApi.RoleManagementEndpoints;

public class DeleteRoleEndpoint(RoleManager<IdentityRole> roleManager, UserManager<ApplicationUser> userManager) : Endpoint<DeleteRoleRequest, Results<NoContent, NotFound>>
{
    public override void Configure()
    {
        Delete("api/roles/{roleId}");
        Roles(BlazorShared.Authorization.Constants.Roles.ADMINISTRATORS);
        AuthSchemes(JwtBearerDefaults.AuthenticationScheme);
        Description(d =>
        {
            d.Produces(StatusCodes.Status204NoContent);
            d.ProducesProblemFE(StatusCodes.Status400BadRequest);
            d.Produces(StatusCodes.Status404NotFound);
            d.WithTags("RoleManagementEndpoints");
        }
        );
    }

    public override async Task<Results<NoContent, NotFound>> ExecuteAsync(DeleteRoleRequest request, CancellationToken ct)
    {
        var roleToDelete = await roleManager.FindByIdAsync(request.RoleId);
        if (roleToDelete is null)
        {
            return TypedResults.NotFound();
        }

        if (string.IsNullOrEmpty(roleToDelete.Name))
        {
            ThrowError(r => r.RoleId, "The role has no name and cannot be deleted.");
        }

        // Without this, the RoleManager will delete the role and treat it as a cascading delete.
        // If we accidentally deleted an important role, that would not be a good day.
        var usersWithRole = await userManager.GetUsersInRoleAsync(roleToDelete.Name);
        if (usersWithRole.Any())
        {
            throw new RoleStillAssignedException($"The {roleToDelete.Name} role is in use and cannot be deleted.");
        }

        var result = await roleManager.DeleteAsync(roleToDelete);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                AddError(r => r.RoleId, error.Description, error.Code);
            }
            ThrowIfAnyErrors();
        }

        return TypedResults.NoContent();

    }
}
