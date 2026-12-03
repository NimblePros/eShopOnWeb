using System.Text.Json.Serialization;

namespace Microsoft.eShopWeb.PublicApi.AuthEndpoints;

public class AuthenticateRequest : BaseRequest
{
    [JsonPropertyName("username")]
    public string UserName { get; set; }
    public string Password { get; set; }
}
