using Microsoft.AspNetCore.Identity;

namespace EventHub.Models;

public class ApplicationUser : IdentityUser
{

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual ICollection<Event> Events { get; set; } = new List<Event>();
}