using EventHub.Validations;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventHub.Models;

public class Event
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Titlul este obligatoriu")]
    [StringLength(100, ErrorMessage = "Titlul nu poate avea mai mult de 100 de caractere")]
    [MinLength(5, ErrorMessage = "Titlul trebuie să aibă cel puțin 5 caractere")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea evenimentului este obligatorie")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Data evenimentului este obligatorie")]
    [FutureDateValidation]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Locația este obligatorie")]
    public string Location { get; set; } = string.Empty;

    // Adăugăm un string unde vom salva calea imaginii sau a videoclipului
    [Required(ErrorMessage = "Imaginea este obligatorie")]
    public string Image { get; set; } = string.Empty;

    [Required(ErrorMessage = "Categoria este obligatorie")]
    public int? CategoryId { get; set; }

    public virtual Category? Category { get; set; }

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    [NotMapped]
    public IEnumerable<SelectListItem> Categ { get; set; } = Enumerable.Empty<SelectListItem>();

    public string? UserId { get; set; }
    public virtual ApplicationUser? User { get; set; }
  
}
