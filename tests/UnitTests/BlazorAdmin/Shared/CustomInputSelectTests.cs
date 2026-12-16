using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using BlazorAdmin.Shared;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Shared;

[Collection("BlazorAdmin components")]
public class CustomInputSelectTests : BunitContext
{
    [Fact]
    public async Task KeepsValueAndReportsValidationMessageGivenNonNumericOptionSelectedForInt()
    {
        var item = new Item { BrandId = 2 };
        var editContext = new EditContext(item);
        Expression<Func<int>> brandId = () => item.BrandId;
        var cut = Render<CustomInputSelect<int>>(parameters => parameters
            .Add(p => p.Value, item.BrandId)
            .Add(p => p.ValueChanged, value => item.BrandId = value)
            .Add(p => p.ValueExpression, brandId)
            .Add(p => p.ChildContent, "<option value=\"any\">Any brand</option><option value=\"2\">Fabrikam</option>")
            .AddCascadingValue(editContext));

        await cut.Find("select").ChangeAsync("any");

        Assert.Equal(new[] { "The selected value any is not a valid number." }, editContext.GetValidationMessages(FieldIdentifier.Create(brandId)));
        Assert.Equal(2, item.BrandId);
    }

    [Fact]
    public async Task BindsSelectedOptionGivenNonIntValueType()
    {
        var item = new Item { Brand = "Contoso" };
        var editContext = new EditContext(item);
        Expression<Func<string>> brand = () => item.Brand;
        var cut = Render<CustomInputSelect<string>>(parameters => parameters
            .Add(p => p.Value, item.Brand)
            .Add(p => p.ValueChanged, value => item.Brand = value)
            .Add(p => p.ValueExpression, brand)
            .Add(p => p.ChildContent, "<option value=\"Contoso\">Contoso</option><option value=\"Fabrikam\">Fabrikam</option>")
            .AddCascadingValue(editContext));

        await cut.Find("select").ChangeAsync("Fabrikam");

        Assert.Equal("Fabrikam", item.Brand);
        Assert.Empty(editContext.GetValidationMessages());
    }

    private sealed class Item
    {
        public int BrandId { get; set; }

        public string Brand { get; set; } = string.Empty;
    }
}
