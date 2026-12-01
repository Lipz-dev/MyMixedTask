using System.ComponentModel.DataAnnotations;

namespace AuthenticationAPI.DTOs.Request;

public record WorkPageCreate(
    [StringLength(30)]
    string Title,
    string Content
);