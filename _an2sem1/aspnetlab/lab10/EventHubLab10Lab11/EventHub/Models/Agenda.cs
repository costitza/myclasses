using System.ComponentModel.DataAnnotations;

namespace EventHub.Models;

// EXERCIȚIUL 1: agenda – colecția de evenimente a unui utilizator
public class Agenda
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele agendei este obligatoriu")]
    public string Name { get; set; } = string.Empty;

    // cheie externă (FK) - utilizatorul care a creat agenda; valoarea se
    // setează în Controller, din contul autentificat (nu din formular)
    public string? UserId { get; set; }

    // proprietatea de navigație - utilizatorul care a creat agenda
    public virtual ApplicationUser? User { get; set; }

    // relația many-to-many cu Event (tabelul asociativ EventAgenda)
    public virtual ICollection<EventAgenda> EventAgendas { get; set; }
        = new List<EventAgenda>();
}
