using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.Extensions;

namespace Microsoft.eShopWeb.PublicApi.RoleMembershipEndpoints;

public class RoleMembershipGetByNameEndpoint(UserManager<ApplicationUser> userManager) : Endpoint<GetRoleMembershipRequest, Ok<GetRoleMembershipResponse>>
{
    public override void Configure()
    {
        Get("api/roles/{roleName}/members");
        Roles(BlazorShared.Authorization.Constants.Roles.ADMINISTRATORS);
        AuthSchemes(JwtBearerDefaults.AuthenticationScheme);
        Description(d =>
            d.Produces<GetRoleMembershipResponse>()
            .WithTags("RoleManagementEndpoints"));
    }

    public override async Task<Ok<GetRoleMembershipResponse>> ExecuteAsync(GetRoleMembershipRequest request, CancellationToken ct)
    {
        var response = new GetRoleMembershipResponse(request.CorrelationId());

        // Identity returns an empty list (never null) for a role with no members or an unknown role.
        var members = await userManager.GetUsersInRoleAsync(request.RoleName);

        response.RoleMembers = [.. members.Select(m => m.ToUserDto())];
        return TypedResults.Ok(response);
    }
}
