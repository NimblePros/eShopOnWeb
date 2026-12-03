using Microsoft.eShopWeb.ApplicationCore.Entities;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Entities.CatalogBrandTests;

public class CatalogBrandConstructor
{
    [Fact]
    public void SetsBrand()
    {
        var brand = new CatalogBrand(".NET");

        Assert.Equal(".NET", brand.Brand);
    }
}
