namespace AuthenticationAPI.DTOs.Response;

public record WorkPageResponse(
    string Title,
    string Content,
    DateTime ReleaseDate,
    List<string> Users
);