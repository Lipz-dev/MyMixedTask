namespace AuthenticationAPI.DTOs.Request;

/// <summary>Credentials used to authenticate a user.</summary>
public sealed record UserLoginRequest(
    string Email,
    string Password);