using Microsoft.eShopWeb.PublicApi;
using Xunit;

namespace PublicApiUnitTests;

public class ImageValidatorsTests
{
    private const int MaximumBytes = 512000;

    [Theory]
    [InlineData("photo.jpg")]
    [InlineData("photo.jpeg")]
    [InlineData("photo.png")]
    [InlineData("photo.gif")]
    [InlineData("PHOTO.JPG")]
    [InlineData("photo.Png")]
    public void AcceptsSupportedExtensions(string fileName)
    {
        Assert.True(new byte[1].IsValidImage(fileName));
    }

    [Theory]
    [InlineData("photo.bmp")]
    [InlineData("photo.jpg.exe")]
    [InlineData("photo")]
    [InlineData("")]
    public void RejectsUnsupportedOrMissingExtensions(string fileName)
    {
        Assert.False(new byte[1].IsValidImage(fileName));
    }

    [Fact]
    public void RejectsNullData()
    {
        byte[]? data = null;

        Assert.False(data!.IsValidImage("photo.jpg"));
    }

    [Fact]
    public void RejectsEmptyData()
    {
        Assert.False(Array.Empty<byte>().IsValidImage("photo.jpg"));
    }

    [Fact]
    public void AcceptsDataAtMaximumSize()
    {
        Assert.True(new byte[MaximumBytes].IsValidImage("photo.jpg"));
    }

    [Fact]
    public void RejectsDataOverMaximumSize()
    {
        Assert.False(new byte[MaximumBytes + 1].IsValidImage("photo.jpg"));
    }
}
