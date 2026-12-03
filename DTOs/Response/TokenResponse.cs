namespace AuthenticationAPI.DTOs.Response;

/// <summary>Contains the access token returned after successful authentication.</summary>
public sealed record TokenResponse(string Token);
