namespace EventHub.Models;

// EXERCIȚIUL 1: tabelul asociativ care face legătura dintre Event și Agenda:
// un eveniment poate face parte din mai multe agende,
// iar o agendă poate conține mai multe evenimente
public class EventAgenda
{
    // cheia primară compusă (EventId, AgendaId) se configurează în
    // ApplicationDbContext, în metoda OnModelCreating; fiind cheie primară,
    // aceeași pereche eveniment–agendă nu poate fi salvată de două ori
    public int EventId { get; set; }

    public int AgendaId { get; set; }

    public virtual Event? Event { get; set; }

    public virtual Agenda? Agenda { get; set; }

    // data și ora la care evenimentul a fost adăugat în agendă
    public DateTime AddedDate { get; set; }
}
