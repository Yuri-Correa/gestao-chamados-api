using GestaoChamados.Domain.Enums;

namespace GestaoChamados.Domain.Entities;

public class TicketCategoryDefinition
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public TicketPriority DefaultPriority { get; set; } = TicketPriority.Medium;
    public Guid? ParentId { get; set; }
    public TicketCategoryDefinition? Parent { get; set; }
    public ICollection<TicketCategoryDefinition> Children { get; set; } = [];
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
