using GestaoChamados.Domain.Enums;

namespace GestaoChamados.Domain.Entities;

public class Ticket
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketCategory Category { get; set; }
    public Guid? CategoryItemId { get; set; }
    public TicketCategoryDefinition? CategoryItem { get; set; }
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public Guid RequesterId { get; set; }
    public User Requester { get; set; } = null!;
    public Guid? AssigneeId { get; set; }
    public User? Assignee { get; set; }
    public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public bool IsOverdue { get; set; }

    public ICollection<TicketComment> Comments { get; set; } = [];
    public ICollection<TicketHistory> History { get; set; } = [];
    public ICollection<TicketAttachment> Attachments { get; set; } = [];
}
