using EventHub.Validations;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventHub.Models;

// atributele de validare (VEZI Curs 8 – Atribute de validare)
// IValidatableObject – validare la nivelul modelului (metoda Validate de la final)
public class Event : IValidatableObject
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Titlul este obligatoriu")]
    [StringLength(100, ErrorMessage = "Titlul nu poate avea mai mult de 100 de caractere")]
    [MinLength(5, ErrorMessage = "Titlul trebuie să aibă cel puțin 5 caractere")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea evenimentului este obligatorie")]
    public string Description { get; set; } = string.Empty;

    // data și ora la care are loc evenimentul
    // DateTime? – atunci când câmpul nu este completat, proprietatea primește null,
    // iar [Required] afișează mesajul de mai jos (în baza de date coloana rămâne NOT NULL)
    // [FutureDateValidation] – validare custom (folderul Validations): data trebuie să fie în viitor
    [Required(ErrorMessage = "Data evenimentului este obligatorie")]
    [FutureDateValidation]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Locația este obligatorie")]
    public string Location { get; set; } = string.Empty;

    // relație configurată folosind convențiile de nume din EF
    // int? – atunci când nu se selectează nicio categorie, proprietatea primește null,
    // iar [Required] afișează mesajul de mai jos (în baza de date coloana rămâne NOT NULL)
    [Required(ErrorMessage = "Categoria este obligatorie")]
    public int? CategoryId { get; set; }

    // proprietatea de navigație este nullable: formularul trimite doar CategoryId, nu și obiectul
    // Category; fără ?, validarea ar cere și categoria (mesajul „The Category field is required.”)
    public virtual Category? Category { get; set; }

    // cheia externă către utilizatorul care a publicat evenimentul (organizatorul)
    // string? – valoarea nu vine din formular, ci se setează în Controller, din contul autentificat;
    // o proprietate string fără ? ar fi validată ca obligatorie, iar ModelState.IsValid ar fi fals
    public string? UserId { get; set; }

    // proprietatea de navigație are valoare doar dacă utilizatorul este încărcat cu Include
    public virtual ApplicationUser? User { get; set; }

    // colecția rămâne nenullable și inițializată (o listă goală trece de validare)
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    // EXERCIȚIUL 1: relația many-to-many cu Agenda (tabelul asociativ EventAgenda)
    public virtual ICollection<EventAgenda> EventAgendas { get; set; }
        = new List<EventAgenda>();

    // lista categoriilor pentru dropdown-ul din formularele New și Edit
    // (id-ul categoriei și denumirea acesteia);
    // [NotMapped] – proprietatea nu devine coloană în baza de date
    [NotMapped]
    public IEnumerable<SelectListItem> Categ { get; set; } = Enumerable.Empty<SelectListItem>();

    // Validare la nivelul modelului (IValidatableObject): o regulă care folosește mai multe proprietăți.
    // Metoda se apelează după validările de pe proprietăți (doar dacă acestea au trecut).
    // yield return adaugă o eroare în lista returnată; o listă goală înseamnă model valid.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // un eveniment online trebuie să aibă în descriere linkul de participare
        if (Location.Trim().Equals("Online", StringComparison.OrdinalIgnoreCase)
            && !Description.Contains("https://"))
        {
            // al doilea parametru leagă mesajul de câmpul Description (apare lângă câmp)
            yield return new ValidationResult(
                "Pentru un eveniment online, descrierea trebuie să conțină linkul de participare (https://...)",
                new[] { nameof(Description) });
        }
    }
}
