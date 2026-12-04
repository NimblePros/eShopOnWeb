using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Infrastructure.Identity;

public class JwtSettingsValidatorTests
{
    private const string ValidSigningKey = "a-cryptographically-random-production-key-0123456789";

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FailsWhenSigningKeyIsMissing(string signingKey)
    {
        var result = Validate("Production", new JwtSettings { SigningKey = signingKey });

        Assert.True(result.Failed);
        Assert.Contains($"'{JwtSettings.CONFIG_NAME}:SigningKey'", result.FailureMessage);
    }

    [Fact]
    public void FailsWhenSigningKeyIsShorterThanMinimum()
    {
        var shortKey = new string('k', JwtSettings.MINIMUM_KEY_BYTES - 1);

        var result = Validate("Production", new JwtSettings { SigningKey = shortKey });

        Assert.True(result.Failed);
        Assert.Contains($"at least {JwtSettings.MINIMUM_KEY_BYTES} bytes", result.FailureMessage);
    }

    [Fact]
    public void MeasuresSigningKeyLengthInUtf8Bytes()
    {
        // 16 two-byte characters: too short as a string, but exactly the minimum in UTF-8 bytes.
        var multiByteKey = new string('é', JwtSettings.MINIMUM_KEY_BYTES / 2);

        var result = Validate("Production", new JwtSettings { SigningKey = multiByteKey });

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void FailsWhenDevelopmentKeyIsUsedOutsideLocalDevelopment(string environmentName)
    {
        var result = Validate(environmentName, new JwtSettings { SigningKey = JwtSettings.DEVELOPMENT_SIGNING_KEY });

        Assert.True(result.Failed);
        Assert.Contains($"'{environmentName}' environment", result.FailureMessage);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Docker")]
    [InlineData("Testing")]
    public void AllowsDevelopmentKeyInLocalDevelopment(string environmentName)
    {
        var result = Validate(environmentName, new JwtSettings { SigningKey = JwtSettings.DEVELOPMENT_SIGNING_KEY });

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void FailsWhenTokenLifetimeIsNotPositive(int tokenLifetimeMinutes)
    {
        var result = Validate("Production", new JwtSettings
        {
            SigningKey = ValidSigningKey,
            TokenLifetimeMinutes = tokenLifetimeMinutes,
        });

        Assert.True(result.Failed);
        Assert.Contains("lifetime must be greater than zero", result.FailureMessage);
    }

    [Fact]
    public void SucceedsWithValidSettings()
    {
        var result = Validate("Production", new JwtSettings { SigningKey = ValidSigningKey });

        Assert.True(result.Succeeded);
    }

    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(string environmentName, JwtSettings settings)
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);
        return new JwtSettingsValidator(environment).Validate(name: null, settings);
    }
}
