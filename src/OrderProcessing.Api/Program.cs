using Microsoft.Extensions.Options;
using OrderProcessing.Api.Configuration;
using OrderProcessing.Api.Extensions;
using OrderProcessing.Infrastructure.Hosting;

var builder = WebApplication.CreateBuilder(args);

StartupConfigurationValidator.ValidateRequiredConfiguration(builder.Configuration, builder.Environment);

builder.AddSerilogLogging();
builder.Services.AddApiServices(builder.Configuration);
builder.Services.AddSingleton<IValidateOptions<OrderProcessing.Infrastructure.Identity.JwtSettings>, JwtSettingsValidator>();

var app = builder.Build();

app.ConfigurePipeline();
Infrastructure.DependencyInjection.ConfigureRecurringJobs(app.Configuration);
await app.InitializeDatabaseAsync();

app.Run();

public partial class Program;
