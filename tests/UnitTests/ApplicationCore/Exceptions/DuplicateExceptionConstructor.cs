using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Exceptions;

public class DuplicateExceptionConstructor
{
    [Fact]
    public void SetsMessage()
    {
        var exception = new DuplicateException("A catalog item with this name already exists.");

        Assert.Equal("A catalog item with this name already exists.", exception.Message);
    }
}
