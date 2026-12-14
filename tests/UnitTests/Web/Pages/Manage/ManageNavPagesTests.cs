using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.eShopWeb.Web.Pages.Manage;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Pages.Manage;

public class ManageNavPagesTests
{
    [Theory]
    [InlineData("ExternalLogins")]
    [InlineData("externallogins")]
    public void ReturnsActiveGivenExternalLoginsIsTheActivePage(string activePage)
    {
        var viewContext = CreateViewContext(activePage);

        var cssClass = ManageNavPages.ExternalLoginsNavClass(viewContext);

        Assert.Equal("active", cssClass);
    }

    [Fact]
    public void ReturnsEmptyGivenAnotherPageIsActive()
    {
        var viewContext = CreateViewContext(ManageNavPages.Index);

        var cssClass = ManageNavPages.ExternalLoginsNavClass(viewContext);

        Assert.Equal(string.Empty, cssClass);
    }

    private static ViewContext CreateViewContext(string activePage)
    {
        var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary());
        viewData.AddActivePage(activePage);
        return new ViewContext { ViewData = viewData };
    }
}
