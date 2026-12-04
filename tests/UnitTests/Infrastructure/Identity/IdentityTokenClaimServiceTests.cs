using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Infrastructure.Identity;

public class IdentityTokenClaimServiceTests
{
    private const string UserName = "demouser@microsoft.com";

    private readonly UserManager<ApplicationUser> _userManager =
        Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null, null, null, null, null, null, null, null);
    private readonly JwtSettings _jwtSettings = new()
    {
        SigningKey = "a-cryptographically-random-production-key-0123456789",
        Issuer = "test-issuer",
        Audience = "test-audience",
        TokenLifetimeMinutes = 15,
    };

    [Fact]
    public async Task ThrowsWhenUserDoesNotExist()
    {
        _userManager.FindByNameAsync(UserName).Returns((ApplicationUser?)null);

        var exception = await Assert.ThrowsAsync<UserNotFoundException>(
            () => CreateService().GetTokenAsync(UserName));

        Assert.Contains(UserName, exception.Message);
    }

    [Fact]
    public async Task ReturnsSignedTokenWithNameAndRoleClaims()
    {
        var user = new ApplicationUser { UserName = UserName };
        _userManager.FindByNameAsync(UserName).Returns(user);
        _userManager.GetRolesAsync(user).Returns(["Administrators", "Product Managers"]);

        var token = await CreateService().GetTokenAsync(UserName);

        var principal = ValidateToken(token, out var securityToken);
        Assert.Equal(UserName, principal.FindFirstValue(ClaimTypes.Name));
        Assert.Equal(["Administrators", "Product Managers"], principal.FindAll(ClaimTypes.Role).Select(c => c.Value));
        Assert.Equal(SecurityAlgorithms.HmacSha256, ((JwtSecurityToken)securityToken).Header.Alg);
    }

    [Fact]
    public async Task ReturnsTokenWithoutRoleClaimsForUserWithNoRoles()
    {
        var user = new ApplicationUser { UserName = UserName };
        _userManager.FindByNameAsync(UserName).Returns(user);
        _userManager.GetRolesAsync(user).Returns([]);

        var token = await CreateService().GetTokenAsync(UserName);

        var principal = ValidateToken(token, out _);
        Assert.Equal(UserName, principal.FindFirstValue(ClaimTypes.Name));
        Assert.Empty(principal.FindAll(ClaimTypes.Role));
    }

    [Fact]
    public async Task TokenExpiresAfterConfiguredLifetime()
    {
        var user = new ApplicationUser { UserName = UserName };
        _userManager.FindByNameAsync(UserName).Returns(user);
        _userManager.GetRolesAsync(user).Returns([]);
        var before = DateTime.UtcNow;

        var token = await CreateService().GetTokenAsync(UserName);

        var expires = new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo;
        var expected = before.AddMinutes(_jwtSettings.TokenLifetimeMinutes);
        // JWT expiry has one-second precision.
        Assert.InRange(expires, expected.AddSeconds(-1), expected.AddMinutes(1));
    }

    private IdentityTokenClaimService CreateService() =>
        new(_userManager, Options.Create(_jwtSettings));

    private ClaimsPrincipal ValidateToken(string token, out SecurityToken securityToken)
    {
        var handler = new JwtSecurityTokenHandler();
        return handler.ValidateToken(token, new TokenValidationParameters
        {
            ValidIssuer = _jwtSettings.Issuer,
            ValidAudience = _jwtSettings.Audience,
            IssuerSigningKey = _jwtSettings.GetSecurityKey(),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name,
        }, out securityToken);
    }
}
