using GestaoChamados.Application.Dtos;
using GestaoChamados.Domain.Entities;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Domain.Features;
using GestaoChamados.Infrastructure.Data;
using GestaoChamados.Infrastructure.Security;
using GestaoChamados.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace GestaoChamados.Tests;

public class TicketServiceTests
{
    private static TicketService CreateService(AppDbContext db)
    {
        var config = new ConfigurationBuilder().Build();
        var email = new EmailService(config, NullLogger<EmailService>.Instance);
        var notifications = new NotificationService(db, email);
        var sla = new SlaService(db);
        var categories = new TicketCategoryService(db);
        return new TicketService(db, sla, notifications, email, categories);
    }

    private static UserClaims Claims(User u) =>
        new(u.Id, u.Email, u.Name, u.Role, u.DemoScenario);

    [Fact]
    public async Task ListAsync_filters_by_search_and_status()
    {
        await using var db = TestDb.Create();
        var admin = TestDb.AddUser(db, "admin@test.local", UserRole.Admin);
        var ticket = TestDb.AddTicket(db, admin, title: "Impressora quebrada", status: TicketStatus.Open);
        TestDb.AddTicket(db, admin, title: "Outro assunto", status: TicketStatus.Closed);

        var svc = CreateService(db);
        var features = DemoFeatureFlags.For(DemoScenario.Complete);
        var list = await svc.ListAsync(Claims(admin), "impressora", null, null, TicketStatus.Open, CancellationToken.None);

        Assert.Single(list);
        Assert.Equal(ticket.Id, list[0].Id);
    }

    [Fact]
    public async Task CreateAsync_persists_ticket_and_history()
    {
        await using var db = TestDb.Create();
        var requester = TestDb.AddUser(db, "sol@test.local", UserRole.Requester);
        var svc = CreateService(db);
        var features = DemoFeatureFlags.For(DemoScenario.Complete);

        var detail = await svc.CreateAsync(
            new CreateTicketRequest("Novo", "Desc", TicketCategoryService.SystemRootId, TicketPriority.High),
            Claims(requester),
            features);

        Assert.Equal("Novo", detail.Title);
        Assert.True(await db.TicketHistories.AnyAsync(h => h.TicketId == detail.Id));
    }

    [Fact]
    public async Task UpdateAsync_resolves_and_sets_timestamps()
    {
        await using var db = TestDb.Create();
        var admin = TestDb.AddUser(db, "admin2@test.local", UserRole.Admin);
        var ticket = TestDb.AddTicket(db, admin, status: TicketStatus.InProgress);
        var svc = CreateService(db);
        var features = DemoFeatureFlags.For(DemoScenario.Complete);

        var updated = await svc.UpdateAsync(
            ticket.Id,
            new UpdateTicketRequest(ticket.Title, ticket.Description, ticket.CategoryItemId!.Value, ticket.Priority,
                TicketStatus.Resolved, null),
            Claims(admin),
            features);

        Assert.NotNull(updated);
        Assert.Equal(TicketStatus.Resolved, updated!.Status);
        var row = await db.Tickets.FindAsync(ticket.Id);
        Assert.NotNull(row!.ClosedAt);
        Assert.NotNull(row.ResolvedAt);
    }

    [Fact]
    public async Task GetAsync_denies_access_to_other_requester()
    {
        await using var db = TestDb.Create();
        var owner = TestDb.AddUser(db, "owner@test.local", UserRole.Requester);
        var other = TestDb.AddUser(db, "other@test.local", UserRole.Requester);
        var ticket = TestDb.AddTicket(db, owner);
        var svc = CreateService(db);

        var result = await svc.GetAsync(ticket.Id, Claims(other), DemoFeatureFlags.For(DemoScenario.Complete));
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_assigns_attendant_and_notifies()
    {
        await using var db = TestDb.Create();
        var admin = TestDb.AddUser(db, "adm@test.local", UserRole.Admin);
        var attendant = TestDb.AddUser(db, "at@test.local", UserRole.Attendant);
        var ticket = TestDb.AddTicket(db, admin, status: TicketStatus.Open);
        var svc = CreateService(db);
        var features = DemoFeatureFlags.For(DemoScenario.Complete);

        await svc.UpdateAsync(
            ticket.Id,
            new UpdateTicketRequest(ticket.Title, ticket.Description, ticket.CategoryItemId!.Value, ticket.Priority,
                TicketStatus.InProgress, attendant.Id),
            Claims(admin),
            features);

        var row = await db.Tickets.FindAsync(ticket.Id);
        Assert.Equal(attendant.Id, row!.AssigneeId);
        Assert.True(await db.Notifications.AnyAsync(n => n.UserId == attendant.Id));
    }

    [Fact]
    public async Task CreatePublicAsync_registers_ticket_for_contact()
    {
        await using var db = TestDb.Create();
        var svc = CreateService(db);
        var email = $"portal.{Guid.NewGuid():N}@example.com";

        var (result, error) = await svc.CreatePublicAsync(
            new PublicCreateTicketRequest(
                "Problema no portal",
                "Descrição detalhada",
                TicketCategoryService.GeneralRootId,
                TicketPriority.Medium,
                "Visitante Teste",
                email,
                "11999990000"),
            CancellationToken.None);

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.True(result!.Number > 0);
        Assert.True(await db.Tickets.AnyAsync(t => t.Number == result.Number));
    }
}

public class NotificationServiceTests
{
    [Fact]
    public async Task NotifyTicketEventAsync_notifies_requester_and_assignee()
    {
        await using var db = TestDb.Create();
        var requester = TestDb.AddUser(db, "req-n@test.local", UserRole.Requester, DemoScenario.Recommended);
        var assignee = TestDb.AddUser(db, "att-n@test.local", UserRole.Attendant, DemoScenario.Recommended);
        var ticket = TestDb.AddTicket(db, requester, assignee: assignee);
        var config = new ConfigurationBuilder().Build();
        var svc = new NotificationService(db, new EmailService(config, NullLogger<EmailService>.Instance));

        await svc.NotifyTicketEventAsync(ticket.Id, "Evento", "Msg", CancellationToken.None);

        Assert.Equal(2, await db.Notifications.CountAsync());
    }

    [Fact]
    public async Task NotifyUserAsync_creates_in_app_notification()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "n@test.local", UserRole.Requester, DemoScenario.Recommended);
        var config = new ConfigurationBuilder().Build();
        var svc = new NotificationService(db, new EmailService(config, NullLogger<EmailService>.Instance));
        var features = DemoFeatureFlags.For(DemoScenario.Recommended);

        await svc.NotifyUserAsync(user.Id, null, "Título", "Msg", features, CancellationToken.None);

        Assert.True(await db.Notifications.AnyAsync(n => n.UserId == user.Id && n.Title == "Título"));
    }

    [Fact]
    public async Task MarkReadAsync_marks_notification()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "read@test.local");
        var id = Guid.NewGuid();
        db.Notifications.Add(new Notification
        {
            Id = id,
            UserId = user.Id,
            Title = "T",
            Message = "M"
        });
        await db.SaveChangesAsync();

        var config = new ConfigurationBuilder().Build();
        var svc = new NotificationService(db, new EmailService(config, NullLogger<EmailService>.Instance));
        await svc.MarkReadAsync(id, user.Id, CancellationToken.None);

        var n = await db.Notifications.FindAsync(id);
        Assert.True(n!.IsRead);
    }

    [Fact]
    public async Task ListAsync_returns_user_notifications()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "list-n@test.local");
        db.Notifications.Add(new Notification { Id = Guid.NewGuid(), UserId = user.Id, Title = "A", Message = "1" });
        await db.SaveChangesAsync();

        var config = new ConfigurationBuilder().Build();
        var svc = new NotificationService(db, new EmailService(config, NullLogger<EmailService>.Instance));
        var list = await svc.ListAsync(user.Id, CancellationToken.None);

        Assert.Single(list);
    }
}

public class DashboardServiceTests
{
    [Fact]
    public async Task GetAsync_counts_open_in_analysis_and_in_progress_separately()
    {
        await using var db = TestDb.Create();
        var admin = TestDb.AddUser(db, "dash@test.local", UserRole.Admin);
        TestDb.AddTicket(db, admin, status: TicketStatus.Open);
        TestDb.AddTicket(db, admin, status: TicketStatus.InAnalysis);
        TestDb.AddTicket(db, admin, status: TicketStatus.InProgress);
        TestDb.AddTicket(db, admin, status: TicketStatus.Closed);

        var svc = new DashboardService(db, new SlaService(db));
        var dto = await svc.GetAsync(
            new UserClaims(admin.Id, admin.Email, admin.Name, admin.Role, admin.DemoScenario),
            DemoFeatureFlags.For(DemoScenario.Complete),
            CancellationToken.None);

        Assert.Equal(4, dto.Total);
        Assert.Equal(1, dto.Open);
        Assert.Equal(1, dto.InAnalysis);
        Assert.Equal(1, dto.InProgress);
        Assert.Equal(1, dto.Closed);
        Assert.Contains("Open", dto.ByStatus.Keys);
        Assert.Contains("InProgress", dto.ByStatus.Keys);
    }

    [Fact]
    public async Task GetAsync_resolved_this_month_excludes_older_closed_tickets()
    {
        await using var db = TestDb.Create();
        var admin = TestDb.AddUser(db, "dash-month@test.local", UserRole.Admin);

        var closedThisMonth = TestDb.AddTicket(db, admin, status: TicketStatus.Closed);
        closedThisMonth.ClosedAt = DateTime.UtcNow;
        closedThisMonth.ResolvedAt = DateTime.UtcNow;

        var closedLastMonth = TestDb.AddTicket(db, admin, status: TicketStatus.Resolved);
        closedLastMonth.ClosedAt = DateTime.UtcNow.AddMonths(-1);
        closedLastMonth.ResolvedAt = DateTime.UtcNow.AddMonths(-1);

        await db.SaveChangesAsync();

        var svc = new DashboardService(db, new SlaService(db));
        var dto = await svc.GetAsync(
            new UserClaims(admin.Id, admin.Email, admin.Name, admin.Role, admin.DemoScenario),
            DemoFeatureFlags.For(DemoScenario.Complete),
            CancellationToken.None);

        Assert.Equal(2, dto.Closed);
        Assert.Equal(1, dto.ResolvedThisMonth);
    }
}

public class JwtTokenServiceTests
{
    [Fact]
    public void Generate_returns_non_empty_jwt()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "gestao-chamados-dev-key-min-32-chars!!",
                ["Jwt:Issuer"] = "GestaoChamados",
                ["Jwt:Audience"] = "GestaoChamados"
            })
            .Build();

        var token = JwtTokenService.Generate(
            new UserClaims(Guid.NewGuid(), "u@test.local", "User", UserRole.Admin, DemoScenario.Complete),
            config);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Contains('.', token);
    }
}
