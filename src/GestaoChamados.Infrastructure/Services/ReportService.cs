using GestaoChamados.Application.Dtos;
using GestaoChamados.Domain.Entities;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Infrastructure.Data;
using GestaoChamados.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace GestaoChamados.Infrastructure.Services;

public class ReportService(AppDbContext db)
{
    public async Task<ReportsOverviewDto> GetOverviewAsync(UserClaims user, CancellationToken ct)
    {
        var clientTickets = await LoadClientScopedTicketsAsync(user, ct);
        var clients = BuildClientGroups(clientTickets);

        var analysts = user.Role switch
        {
            UserRole.Requester => Array.Empty<AnalystReportRowDto>(),
            UserRole.Attendant => [await BuildAnalystRowAsync(user.Id, ct)],
            UserRole.Admin => await BuildAllAnalystRowsAsync(ct),
            _ => Array.Empty<AnalystReportRowDto>()
        };

        return new ReportsOverviewDto(clients, analysts);
    }

    private async Task<List<TicketReportRow>> LoadClientScopedTicketsAsync(UserClaims user, CancellationToken ct)
    {
        var query = db.Tickets.AsNoTracking()
            .Include(t => t.Requester)
            .Include(t => t.Assignee)
            .AsQueryable();

        query = user.Role switch
        {
            UserRole.Admin => query,
            UserRole.Attendant => query.Where(t => t.AssigneeId == user.Id),
            UserRole.Requester => query.Where(t => t.RequesterId == user.Id),
            _ => query.Where(_ => false)
        };

        var tickets = await query.OrderByDescending(t => t.OpenedAt).ToListAsync(ct);
        return tickets.Select(t => new TicketReportRow(t, t.Requester, t.Assignee)).ToList();
    }

    private static IReadOnlyList<ClientReportGroupDto> BuildClientGroups(IReadOnlyList<TicketReportRow> scopedTickets)
    {
        if (scopedTickets.Count == 0)
            return [];

        return scopedTickets
            .GroupBy(t => ClientGroupKey(t.Requester))
            .Select(g =>
            {
                var requester = g.First().Requester;
                return new ClientReportGroupDto(
                    requester.ClientDocumentType?.ToString() ?? "NaoInformado",
                    requester.ClientDocumentNumber ?? requester.Id.ToString(),
                    requester.OrganizationName ?? requester.Name,
                    g.Count(t => IsOpen(t.Ticket.Status)),
                    g.Count(t => IsInProgress(t.Ticket.Status)),
                    g.Count(t => IsResolved(t.Ticket.Status)),
                    g.Count(),
                    g.Select(t => ToClientTicket(t)).ToList());
            })
            .OrderBy(g => g.OrganizationName)
            .ToList();
    }

    private async Task<AnalystReportRowDto> BuildAnalystRowAsync(Guid analystId, CancellationToken ct)
    {
        var analyst = await db.Users.AsNoTracking().FirstAsync(u => u.Id == analystId, ct);
        var rows = await db.Tickets.AsNoTracking()
            .Include(t => t.Requester)
            .Include(t => t.Assignee)
            .Where(t => t.AssigneeId == analystId)
            .OrderByDescending(t => t.OpenedAt)
            .ToListAsync(ct);

        return ToAnalystRow(analyst, rows.Select(t => new TicketReportRow(t, t.Requester, t.Assignee)).ToList());
    }

    private async Task<IReadOnlyList<AnalystReportRowDto>> BuildAllAnalystRowsAsync(CancellationToken ct)
    {
        var attendants = await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Attendant)
            .OrderBy(u => u.Name)
            .ToListAsync(ct);

        var ticketRows = await db.Tickets.AsNoTracking()
            .Include(t => t.Requester)
            .Include(t => t.Assignee)
            .Where(t => t.AssigneeId != null)
            .ToListAsync(ct);

        var grouped = ticketRows
            .GroupBy(t => t.AssigneeId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(t => new TicketReportRow(t, t.Requester, t.Assignee)).ToList());

        return attendants
            .Where(a => grouped.ContainsKey(a.Id))
            .Select(a => ToAnalystRow(a, grouped[a.Id]))
            .ToList();
    }

    private static AnalystReportRowDto ToAnalystRow(User analyst, IReadOnlyList<TicketReportRow> rows) =>
        new(
            analyst.Id,
            analyst.Name,
            rows.Count(t => IsOpen(t.Ticket.Status)),
            rows.Count(t => IsInProgress(t.Ticket.Status)),
            rows.Count(t => IsResolved(t.Ticket.Status)),
            rows.Count,
            rows.Select(ToClientTicket).ToList());

    private static ClientReportTicketDto ToClientTicket(TicketReportRow row) =>
        new(
            row.Ticket.Id,
            row.Ticket.Number,
            row.Ticket.Title,
            row.Ticket.Status,
            row.Ticket.Priority,
            row.Ticket.OpenedAt,
            row.Assignee?.Name,
            row.Requester.OrganizationName ?? row.Requester.Name,
            row.Requester.ClientDocumentNumber);

    private static string ClientGroupKey(User requester) =>
        !string.IsNullOrWhiteSpace(requester.ClientDocumentNumber)
            ? $"{requester.ClientDocumentType}:{requester.ClientDocumentNumber.Trim()}"
            : $"user:{requester.Id}";

    private static bool IsOpen(TicketStatus status) => status == TicketStatus.Open;

    private static bool IsInProgress(TicketStatus status) =>
        status is TicketStatus.InAnalysis or TicketStatus.InProgress or TicketStatus.WaitingClient;

    private static bool IsResolved(TicketStatus status) =>
        status is TicketStatus.Resolved or TicketStatus.Closed;

    private sealed record TicketReportRow(Ticket Ticket, User Requester, User? Assignee);
}
