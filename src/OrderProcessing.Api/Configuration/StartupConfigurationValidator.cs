using Microsoft.Extensions.Options;
using OrderProcessing.Infrastructure.Identity;
using OrderProcessing.Infrastructure.Payments;

namespace OrderProcessing.Api.Configuration;

public sealed class JwtSettingsValidator : IValidateOptions<JwtSettings>
{
    public ValidateOptionsResult Validate(string? name, JwtSettings options)
    {
        if (string.IsNullOrWhiteSpace(options.Secret) || options.Secret.Length < 32)
            return ValidateOptionsResult.Fail("Jwt:Secret must be at least 32 characters.");

        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience))
            return ValidateOptionsResult.Fail("Jwt:Issuer and Jwt:Audience are required.");

        return ValidateOptionsResult.Success;
    }
}

public static class StartupConfigurationValidator
{
    public static void ValidateRequiredConfiguration(IConfiguration configuration, IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        if (environment.IsProduction())
        {
            var gatewayProvider = configuration.GetSection(PaymentGatewaySettings.SectionName).GetValue<string>("Provider");
            if (string.Equals(gatewayProvider, PaymentGatewayFactory.Simulated, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "PaymentGateway:Provider must not be 'Simulated' in Production. Use 'Deterministic' or integrate a real provider.");
            }

            if (configuration.GetValue("Cors:AllowAnyOrigin", false))
                throw new InvalidOperationException("Cors:AllowAnyOrigin must be false in Production.");
        }
    }
}
