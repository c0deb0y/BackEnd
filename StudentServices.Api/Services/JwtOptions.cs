namespace StudentServices.Api.Services;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "StudentServices.Api";
    public string Audience { get; set; } = "StudentServices.Frontend";
    public string SigningKey { get; set; } = string.Empty;
    public int LifetimeMinutes { get; set; } = 30;
}
