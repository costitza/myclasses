using System.ComponentModel.DataAnnotations;

namespace EventHub.Models;

public class Review
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Conținutul recenziei este obligatoriu")]
    public string Content { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int EventId { get; set; }
    public virtual Event? Event { get; set; }

    public string? UserId { get; set; }
    public virtual ApplicationUser? User { get; set; }
}
