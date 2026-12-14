using System.ComponentModel.DataAnnotations;

namespace EventHub.Models;

public class Category
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele categoriei este obligatoriu")]
    public string CategoryName { get; set; } = string.Empty;

    // proprietatea de navigație este o colecție: rămâne nenullable și inițializată cu o listă goală,
    // deci validarea formularului de categorie nu o cere (o listă goală nu este null)
    public virtual ICollection<Event> Events { get; set; } = new List<Event>();
}
