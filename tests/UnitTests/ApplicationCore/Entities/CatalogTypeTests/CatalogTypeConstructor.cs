using Microsoft.eShopWeb.ApplicationCore.Entities;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Entities.CatalogTypeTests;

public class CatalogTypeConstructor
{
    [Fact]
    public void SetsType()
    {
        var type = new CatalogType("Mug");

        Assert.Equal("Mug", type.Type);
    }
}
