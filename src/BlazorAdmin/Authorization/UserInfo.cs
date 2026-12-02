using System.Collections.Generic;

namespace BlazorAdmin.Authorization;

public class UserInfo
{
    // A new instance each time, so a caller that changes it cannot affect anyone else.
    public static UserInfo Anonymous => new();
    public bool IsAuthenticated { get; set; }
    public string NameClaimType { get; set; }
    public string RoleClaimType { get; set; }
    public string Token { get; set; }
    public IEnumerable<ClaimValue> Claims { get; set; }
}
