using GestaoChamados.Domain.Enums;

namespace GestaoChamados.Domain.Entities;

public class SlaSetting
{
    public TicketPriority Priority { get; set; }
    public int Hours { get; set; }
}
