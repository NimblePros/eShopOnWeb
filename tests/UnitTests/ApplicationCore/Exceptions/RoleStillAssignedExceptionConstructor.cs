using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Exceptions;

public class RoleStillAssignedExceptionConstructor
{
    [Fact]
    public void SetsMessage()
    {
        var exception = new RoleStillAssignedException("Role is still assigned to users.");

        Assert.Equal("Role is still assigned to users.", exception.Message);
    }
}
