namespace StudentServices.Api.Contracts.Responses;

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, string Username, string Role);
