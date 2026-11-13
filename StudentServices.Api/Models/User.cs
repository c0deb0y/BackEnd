using System.Text.Json.Serialization;

namespace StudentServices.Api.Models;

public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.User;
}

public static class Roles
{
    public const string Admin = "admin";
    public const string User = "user";
}
