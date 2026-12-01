namespace AuthenticationAPI.DTOs.Request;

public record UserCreate(
    string Name,
    string Email,
    string Password
);