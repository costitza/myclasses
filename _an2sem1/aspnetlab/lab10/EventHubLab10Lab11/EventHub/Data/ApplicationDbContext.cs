using EventHub.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Data;

// IdentityDbContext<ApplicationUser> –
// tabelele Identity folosesc clasa proprie ApplicationUser
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Review> Reviews { get; set; }

    // EXERCIȚIUL 1: agendele și tabelul asociativ
    public DbSet<Agenda> Agendas { get; set; }
    public DbSet<EventAgenda> EventAgendas { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // definirea cheii primare compuse
        modelBuilder.Entity<EventAgenda>()
            .HasKey(ea => new { ea.EventId, ea.AgendaId });

        // definirea relațiilor cu modelele Event și Agenda (FK)
        modelBuilder.Entity<EventAgenda>()
            .HasOne(ea => ea.Event)
            .WithMany(ev => ev.EventAgendas)
            .HasForeignKey(ea => ea.EventId);

        modelBuilder.Entity<EventAgenda>()
            .HasOne(ea => ea.Agenda)
            .WithMany(a => a.EventAgendas)
            .HasForeignKey(ea => ea.AgendaId);
    }
}
