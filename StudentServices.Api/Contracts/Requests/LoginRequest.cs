using System.ComponentModel.DataAnnotations;

namespace StudentServices.Api.Contracts.Requests;

public sealed class LoginRequest
{
    [Required, StringLength(100)]
    public string Username { get; init; } = string.Empty;
    [Required, StringLength(1024)]
    public string Password { get; init; } = string.Empty;
}
