using System.ComponentModel.DataAnnotations;

namespace AuthenticationAPI.Models;

public class User
{
    public int Id { get; set; }

    [StringLength(80)]
    required public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    required public string Email { get; set; } = string.Empty;

    [Range(8, 40)]
    required public string Password { get; set; } = string.Empty;

    public Roles Roles { get; set; }

    public int? RefreshTokenId { get; set; }

    public RefreshToken? RefreshToken { get; set; }

    public DateTime CreateAt { get; set; } = DateTime.UtcNow;

    public WorkPage? WorkPage { get; set; }

    public int? WorkPageId { get; set; }
}

public enum Roles
{
    Reader = 1,
    Editor = 2
}