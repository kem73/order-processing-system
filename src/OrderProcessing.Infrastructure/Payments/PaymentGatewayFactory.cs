using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrderProcessing.Application.Common.Interfaces;

namespace OrderProcessing.Infrastructure.Payments;

public static class PaymentGatewayFactory
{
    public const string Simulated = "Simulated";
    public const string Deterministic = "Deterministic";

    public static IServiceCollection AddPaymentGateway(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PaymentGatewaySettings>(configuration.GetSection(PaymentGatewaySettings.SectionName));

        var provider = configuration.GetSection(PaymentGatewaySettings.SectionName).GetValue<string>("Provider") ?? Simulated;

        if (string.Equals(provider, Deterministic, StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IPaymentGateway, DeterministicPaymentGateway>();
        else
            services.AddScoped<IPaymentGateway, SimulatedPaymentGateway>();

        return services;
    }
}
