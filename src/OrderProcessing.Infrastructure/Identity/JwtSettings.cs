namespace OrderProcessing.Infrastructure.Identity;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "OrderProcessing";
    public string Audience { get; set; } = "OrderProcessing";
    public int AccessTokenExpirationMinutes { get; set; } = 60;
}
