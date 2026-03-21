using McpAuth;
using McpAuth.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace McpAuth.Tests;

[Trait("Category", "Phase2")]
public class TokenValidationParametersTests
{
    private JwtBearerOptions GetConfiguredJwtBearerOptions(Action<McpAuthOptions>? customizeOptions = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
            options.Audience = "test-client";
            customizeOptions?.Invoke(options);
        });

        var provider = services.BuildServiceProvider();
        var optionsMonitor = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>();
        return optionsMonitor.Get(JwtBearerDefaults.AuthenticationScheme);
    }

    [Fact]
    public void ClockSkew_DefaultsToOneMinute()
    {
        var jwtOptions = GetConfiguredJwtBearerOptions();

        Assert.Equal(TimeSpan.FromMinutes(1), jwtOptions.TokenValidationParameters.ClockSkew);
    }

    [Fact]
    public void ClockSkew_CustomValueIsRespected()
    {
        var jwtOptions = GetConfiguredJwtBearerOptions(opts =>
            opts.ClockSkew = TimeSpan.FromSeconds(30));

        Assert.Equal(TimeSpan.FromSeconds(30), jwtOptions.TokenValidationParameters.ClockSkew);
    }

    [Fact]
    public void AudienceValidator_RejectsTokenWithNoAudClaim()
    {
        var jwtOptions = GetConfiguredJwtBearerOptions();
        var validator = jwtOptions.TokenValidationParameters.AudienceValidator;

        Assert.NotNull(validator);

        // Empty audiences simulates a token without aud claim
        var result = validator(
            Enumerable.Empty<string>(),
            null!,
            jwtOptions.TokenValidationParameters);

        Assert.False(result);
    }

    [Fact]
    public void AudienceValidator_AcceptsTokenWithMatchingAudience()
    {
        var jwtOptions = GetConfiguredJwtBearerOptions();
        var validator = jwtOptions.TokenValidationParameters.AudienceValidator;

        Assert.NotNull(validator);

        var result = validator(
            new[] { "test-client" },
            null!,
            jwtOptions.TokenValidationParameters);

        Assert.True(result);
    }

    [Fact]
    public void AudienceValidator_RejectsTokenWithWrongAudience()
    {
        var jwtOptions = GetConfiguredJwtBearerOptions();
        var validator = jwtOptions.TokenValidationParameters.AudienceValidator;

        Assert.NotNull(validator);

        var result = validator(
            new[] { "wrong-client" },
            null!,
            jwtOptions.TokenValidationParameters);

        Assert.False(result);
    }

    [Fact]
    public void AudienceValidator_ComparisonIsCaseInsensitive()
    {
        var jwtOptions = GetConfiguredJwtBearerOptions();
        var validator = jwtOptions.TokenValidationParameters.AudienceValidator;

        Assert.NotNull(validator);

        var result = validator(
            new[] { "TEST-CLIENT" },
            null!,
            jwtOptions.TokenValidationParameters);

        Assert.True(result);
    }

    [Fact]
    public void AudienceValidator_TrimsTrailingSlashes()
    {
        var jwtOptions = GetConfiguredJwtBearerOptions();
        var validator = jwtOptions.TokenValidationParameters.AudienceValidator;

        Assert.NotNull(validator);

        var result = validator(
            new[] { "test-client/" },
            null!,
            jwtOptions.TokenValidationParameters);

        Assert.True(result);
    }
}
