using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.eShopWeb.Web.HealthChecks;

public class HomePageHealthCheck : IHealthCheck
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IHttpClientFactory _httpClientFactory;

    public HomePageHealthCheck(
        IHttpContextAccessor httpContextAccessor,
        IHttpClientFactory httpClientFactory)
    {
        _httpContextAccessor = httpContextAccessor;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var request = _httpContextAccessor.HttpContext?.Request;
        if (request is null)
        {
            return HealthCheckResult.Unhealthy(
                "Home page health check requires an active HTTP request.");
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var myUrl = $"{request.Scheme}://{request.Host}";

            var response = await client.GetAsync(myUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return HealthCheckResult.Unhealthy(
                    $"Home page returned {response.StatusCode}");
            }

            var pageContents = await response.Content.ReadAsStringAsync(cancellationToken);
            if (pageContents.Contains(".NET Bot Black Sweatshirt"))
            {
                return HealthCheckResult.Healthy("The check indicates a healthy result.");
            }

            return HealthCheckResult.Unhealthy("The check indicates an unhealthy result.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Home page health check failed.", ex);
        }
    }
}
