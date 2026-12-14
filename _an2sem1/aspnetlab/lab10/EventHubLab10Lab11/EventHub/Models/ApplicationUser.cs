using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventHub.Models;

// clasa proprie pentru utilizatori moștenește IdentityUser
// (Id, UserName, Email, PasswordHash etc.); aici se pot adăuga atribute suplimentare
public class ApplicationUser : IdentityUser
{
    // colecțiile utilizatorului
    // un user poate posta mai multe recenzii
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    // un user (organizator) poate publica mai multe evenimente
    public virtual ICollection<Event> Events { get; set; } = new List<Event>();

    // EXERCIȚIUL 1: un user își poate crea mai multe agende
    public virtual ICollection<Agenda> Agendas { get; set; } = new List<Agenda>();

    // EXERCIȚIUL 2: atribute suplimentare adăugate pentru utilizator
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    // variabilă în care se rețin rolurile existente în baza de date,
    // pentru popularea unui dropdown list (pagina de editare a utilizatorului)
    [NotMapped]
    public IEnumerable<SelectListItem>? AllRoles { get; set; }
}
