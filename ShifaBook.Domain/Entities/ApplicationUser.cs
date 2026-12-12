using Microsoft.AspNetCore.Identity;
using ShifaBook.Domain.Enums;

namespace ShifaBook.Domain.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public UserRole Role { get; set; } = UserRole.Patient;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Patient? Patient { get; set; }
    public Doctor? Doctor { get; set; }
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
