using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Exceptions;

public class EmptyBasketOnCheckoutExceptionConstructor
{
    private const string TestMessage = "Custom empty basket message";

    [Fact]
    public void UsesDefaultMessageGivenNoArguments()
    {
        var exception = new EmptyBasketOnCheckoutException();

        Assert.Equal("Basket cannot have 0 items on checkout", exception.Message);
    }

    [Fact]
    public void SetsMessage()
    {
        var exception = new EmptyBasketOnCheckoutException(TestMessage);

        Assert.Equal(TestMessage, exception.Message);
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public void SetsMessageAndInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new EmptyBasketOnCheckoutException(TestMessage, inner);

        Assert.Equal(TestMessage, exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
