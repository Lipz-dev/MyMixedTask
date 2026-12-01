using System.ComponentModel.DataAnnotations;


namespace AuthenticationAPI.Models;

public class WorkPage
{
    public int Id { get; set; }

    [StringLength(30)]
    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;
    public DateTime ReleaseDate { get; set; }


    public ICollection<User> Users { get; set; } = [];
}