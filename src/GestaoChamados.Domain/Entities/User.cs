using GestaoChamados.Domain.Enums;

namespace GestaoChamados.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DemoScenario DemoScenario { get; set; } = DemoScenario.Complete;
    public ClientDocumentType? ClientDocumentType { get; set; }
    public string? ClientDocumentNumber { get; set; }
    public string? OrganizationName { get; set; }
    public bool ConsentGiven { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public ICollection<Ticket> RequestedTickets { get; set; } = [];
    public ICollection<Ticket> AssignedTickets { get; set; } = [];
    public ICollection<TicketComment> Comments { get; set; } = [];
    public ICollection<TicketHistory> HistoryEntries { get; set; } = [];
    public ICollection<Notification> Notifications { get; set; } = [];
}
