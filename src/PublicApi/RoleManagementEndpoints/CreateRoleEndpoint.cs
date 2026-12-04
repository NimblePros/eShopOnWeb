using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Microsoft.eShopWeb.PublicApi.Extensions;

namespace Microsoft.eShopWeb.PublicApi.RoleManagementEndpoints;

public class CreateRoleEndpoint(RoleManager<IdentityRole> roleManager) : Endpoint<CreateRoleRequest, CreateRoleResponse>
{
    public override void Configure()
    {
        Post("api/roles");
        Roles(BlazorShared.Authorization.Constants.Roles.ADMINISTRATORS);
        AuthSchemes(JwtBearerDefaults.AuthenticationScheme);
        Description(d =>
            d.Produces<CreateRoleResponse>(StatusCodes.Status201Created)
            .ProducesProblemFE(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status409Conflict)
            .WithTags("RoleManagementEndpoints")
        );
    }

    public override async Task HandleAsync(CreateRoleRequest request, CancellationToken ct)
    {
        var response = new CreateRoleResponse(request.CorrelationId());
        var existingRole = await roleManager.FindByNameAsync(request.Name);
        if (existingRole != null)
        {
            throw new DuplicateException($"A role with name {request.Name} already exists");
        }
        var newRole = new IdentityRole(request.Name);
        var createRole = await roleManager.CreateAsync(newRole);
        if (!createRole.Succeeded)
        {
            foreach (var error in createRole.Errors)
            {
                AddError(r => r.Name, error.Description, error.Code);
            }
            ThrowIfAnyErrors();
        }

        var responseRole = await roleManager.FindByNameAsync(request.Name);
        response.Role = responseRole!.ToRoleDto();
        await Send.CreatedAtAsync<RoleGetByIdEndpoint>(new { RoleId = response.Role.Id }, response, cancellation: ct);
    }
}
