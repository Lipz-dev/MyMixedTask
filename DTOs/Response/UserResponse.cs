namespace AuthenticationAPI.DTOs.Response;

public record UserResponse(
    int Id,
    string Name,
    string Email,
    DateTime ReleaseDate,
    string RefreshToken
);