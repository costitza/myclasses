using System.ComponentModel.DataAnnotations;

namespace EventHub.Models;

public class Review
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Conținutul recenziei este obligatoriu")]
    public string Content { get; set; } = string.Empty;

    // data la care a fost postată recenzia (se completează în Controller)
    public DateTime Date { get; set; }

    // cheia externă: id-ul evenimentului (se trimite din formular, prin câmpul ascuns EventId)
    public int EventId { get; set; }

    // cheia externă către utilizatorul care a postat recenzia
    // string? – valoarea nu vine din formular, ci se setează în Controller, din contul autentificat;
    // o proprietate string fără ? ar fi validată ca obligatorie, iar ModelState.IsValid ar fi fals
    public string? UserId { get; set; }

    // proprietatea de navigație are valoare doar dacă utilizatorul este încărcat cu Include
    public virtual ApplicationUser? User { get; set; }

    // proprietatea de navigație este opțională: nu se trimite din formular
    public virtual Event? Event { get; set; }
}
