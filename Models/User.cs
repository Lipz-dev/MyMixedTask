using System.ComponentModel.DataAnnotations;

namespace AuthenticationAPI.Models;

public class User
{
    public int Id { get; set; }

    [StringLength(80)]
    required public string Name { get; set; }

    [StringLength(100)]
    required public string Email { get; set; }

    [Range(8, 40)]
    required public string Password { get; set; }

    public DateTime ReleaseDate { get; set; }

    public WorkPage? WorkPage { get; set; }

    public int? WorkPageId { get; set; }

}