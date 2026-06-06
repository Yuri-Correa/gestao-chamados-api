using GestaoChamados.Application.Dtos;
using GestaoChamados.Domain.Entities;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Domain.Features;
using GestaoChamados.Infrastructure.Data;
using GestaoChamados.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace GestaoChamados.Tests;

public class AuthServiceTests
{
    private static AuthService CreateService(AppDbContext db)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "gestao-chamados-dev-key-min-32-chars!!",
                ["Jwt:Issuer"] = "GestaoChamados",
                ["Jwt:Audience"] = "GestaoChamados",
                ["App:ResetPasswordBaseUrl"] = "http://localhost/reset-password"
            })
            .Build();
        var email = new EmailService(config, NullLogger<EmailService>.Instance);
        return new AuthService(db, config, NullLogger<AuthService>.Instance, email);
    }

    [Fact]
    public async Task LoginAsync_returns_null_for_unknown_email()
    {
        await using var db = TestDb.Create();
        var svc = CreateService(db);
        var result = await svc.LoginAsync(new LoginRequest("nobody@test.local", "x"));
        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_returns_token_for_valid_user()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "user@test.local");
        var svc = CreateService(db);
        var result = await svc.LoginAsync(new LoginRequest(user.Email, TestDb.Password));
        Assert.NotNull(result?.Token);
        Assert.Equal(user.Email, result.User.Email);
    }

    [Fact]
    public async Task LoginAsync_returns_null_for_wrong_password()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "wrong@test.local");
        var svc = CreateService(db);
        var result = await svc.LoginAsync(new LoginRequest(user.Email, "bad"));
        Assert.Null(result);
    }

    [Fact]
    public async Task ForgotPasswordAsync_sends_email_for_existing_user()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "forgot@test.local");
        var svc = CreateService(db);
        var ok = await svc.ForgotPasswordAsync(new ForgotPasswordRequest(user.Email));
        Assert.True(ok);
        Assert.True(await db.PasswordResetTokens.AnyAsync(t => t.UserId == user.Id));
    }

    [Fact]
    public async Task GetMeAsync_returns_user_when_exists()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "me@test.local");
        var svc = CreateService(db);
        var me = await svc.GetMeAsync(user.Id);
        Assert.Equal(user.Email, me?.Email);
    }

    [Fact]
    public async Task ResetPasswordAsync_updates_hash_when_token_valid()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "reset@test.local");
        var token = "abc123";
        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        });
        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var ok = await svc.ResetPasswordAsync(new ResetPasswordRequest(token, "NewPass@456"));
        Assert.True(ok);
        await db.Entry(user).ReloadAsync();
        Assert.True(BCrypt.Net.BCrypt.Verify("NewPass@456", user.PasswordHash));
    }
}

public class SlaServiceTests
{
    [Fact]
    public async Task RefreshOverdueFlags_marks_ticket_when_past_sla()
    {
        await using var db = TestDb.Create();
        db.SlaSettings.Add(new SlaSetting { Priority = TicketPriority.High, Hours = 1 });
        var user = TestDb.AddUser(db, "sla@test.local");
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Number = 9001,
            Title = "SLA test",
            Description = "x",
            Category = TicketCategory.General,
            Priority = TicketPriority.High,
            Status = TicketStatus.Open,
            RequesterId = user.Id,
            OpenedAt = DateTime.UtcNow.AddHours(-5)
        };
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var svc = new SlaService(db);
        await svc.RefreshOverdueFlagsAsync([ticket], enabled: true, CancellationToken.None);

        Assert.True(ticket.IsOverdue);
    }

    [Fact]
    public async Task RefreshOverdueFlags_skips_when_disabled()
    {
        await using var db = TestDb.Create();
        var user = TestDb.AddUser(db, "sla2@test.local");
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Number = 9002,
            Title = "SLA off",
            Description = "x",
            Category = TicketCategory.General,
            Priority = TicketPriority.High,
            Status = TicketStatus.Open,
            RequesterId = user.Id,
            OpenedAt = DateTime.UtcNow.AddHours(-100)
        };
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var svc = new SlaService(db);
        await svc.RefreshOverdueFlagsAsync([ticket], enabled: false, CancellationToken.None);

        Assert.False(ticket.IsOverdue);
    }

    [Fact]
    public async Task GetSettingsAsync_returns_sla_rows()
    {
        await using var db = TestDb.Create();
        db.SlaSettings.Add(new SlaSetting { Priority = TicketPriority.Medium, Hours = 48 });
        await db.SaveChangesAsync();

        var svc = new SlaService(db);
        var list = await svc.GetSettingsAsync(CancellationToken.None);
        Assert.Single(list);
    }

    [Fact]
    public async Task UpdateSettingsAsync_changes_hours()
    {
        await using var db = TestDb.Create();
        db.SlaSettings.Add(new SlaSetting { Priority = TicketPriority.Low, Hours = 24 });
        await db.SaveChangesAsync();

        var svc = new SlaService(db);
        await svc.UpdateSettingsAsync([new(TicketPriority.Low, 12)], CancellationToken.None);

        var row = await db.SlaSettings.FindAsync(TicketPriority.Low);
        Assert.Equal(12, row!.Hours);
    }
}

internal static class TestDb
{
    public const string Password = "Test@123";

    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        SeedCategories(db);
        return db;
    }

    public static User AddUser(AppDbContext db, string email, UserRole role = UserRole.Admin, DemoScenario scenario = DemoScenario.Complete)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = email.Split('@')[0],
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password),
            Role = role,
            DemoScenario = scenario
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    public static Ticket AddTicket(
        AppDbContext db,
        User requester,
        string title = "Chamado teste",
        TicketStatus status = TicketStatus.Open,
        User? assignee = null)
    {
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Number = Random.Shared.Next(2000, 9999),
            Title = title,
            Description = "Descrição teste",
            Category = TicketCategory.General,
            CategoryItemId = TicketCategoryService.GeneralRootId,
            Priority = TicketPriority.Medium,
            Status = status,
            RequesterId = requester.Id,
            AssigneeId = assignee?.Id,
            OpenedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Tickets.Add(ticket);
        db.SaveChanges();
        return ticket;
    }

    private static void SeedCategories(AppDbContext db)
    {
        db.TicketCategoryDefinitions.AddRange(
            new TicketCategoryDefinition
            {
                Id = TicketCategoryService.AccessRootId,
                Name = "Acesso",
                DefaultPriority = TicketPriority.High,
                SortOrder = 1,
                IsActive = true
            },
            new TicketCategoryDefinition
            {
                Id = TicketCategoryService.SystemRootId,
                Name = "Sistema",
                DefaultPriority = TicketPriority.Medium,
                SortOrder = 2,
                IsActive = true
            },
            new TicketCategoryDefinition
            {
                Id = TicketCategoryService.InfrastructureRootId,
                Name = "Infraestrutura",
                DefaultPriority = TicketPriority.High,
                SortOrder = 3,
                IsActive = true
            },
            new TicketCategoryDefinition
            {
                Id = TicketCategoryService.GeneralRootId,
                Name = "Geral",
                DefaultPriority = TicketPriority.Medium,
                SortOrder = 4,
                IsActive = true
            });
        db.SaveChanges();
    }
}
