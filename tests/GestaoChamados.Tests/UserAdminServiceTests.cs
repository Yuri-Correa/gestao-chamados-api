using GestaoChamados.Application.Dtos;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace GestaoChamados.Tests;

public class UserAdminServiceTests
{
    [Fact]
    public async Task CreateAsync_rejects_duplicate_email()
    {
        await using var db = TestDb.Create();
        TestDb.AddUser(db, "existing@test.local");
        var svc = new UserAdminService(db);

        var (user, error) = await svc.CreateAsync(new CreateUserRequest(
            "Novo", "existing@test.local", "Senha@123", UserRole.Requester, DemoScenario.Complete));

        Assert.Null(user);
        Assert.Equal("E-mail já cadastrado.", error);
    }

    [Fact]
    public async Task CreateAsync_creates_user_with_hashed_password()
    {
        await using var db = TestDb.Create();
        var svc = new UserAdminService(db);

        var (user, error) = await svc.CreateAsync(new CreateUserRequest(
            "Novo User", "novo@test.local", "Senha@123", UserRole.Attendant, DemoScenario.Recommended));

        Assert.Null(error);
        Assert.NotNull(user);
        Assert.True(BCrypt.Net.BCrypt.Verify("Senha@123", user!.PasswordHash));
    }

    [Fact]
    public async Task UpdateAsync_reactivates_deleted_user()
    {
        await using var db = TestDb.Create();
        var existing = TestDb.AddUser(db, "del@test.local");
        existing.IsDeleted = true;
        await db.SaveChangesAsync();

        var admin = TestDb.AddUser(db, "admin-upd@test.local", UserRole.Admin);
        var svc = new UserAdminService(db);
        var (user, error) = await svc.UpdateAsync(existing.Id, admin.Id, new UpdateUserRequest(
            existing.Name, existing.Email, UserRole.Requester, DemoScenario.Complete, Reactivate: true, CurrentPassword: TestDb.Password));

        Assert.Null(error);
        Assert.False(user!.IsDeleted);
    }

    [Fact]
    public async Task ListAssigneesAsync_returns_attendants_only()
    {
        await using var db = TestDb.Create();
        TestDb.AddUser(db, "atendente@test.local", UserRole.Attendant);
        var svc = new UserAdminService(db);

        var list = await svc.ListAssigneesAsync();
        Assert.Single(list);
    }

    [Fact]
    public async Task SoftDeleteAsync_rejects_wrong_password()
    {
        await using var db = TestDb.Create();
        var admin = TestDb.AddUser(db, "admin@test.local", UserRole.Admin);
        var target = TestDb.AddUser(db, "target@test.local", UserRole.Requester);
        var svc = new UserAdminService(db);

        var error = await svc.SoftDeleteAsync(target.Id, admin.Id, "SenhaErrada", CancellationToken.None);

        Assert.Equal("Senha incorreta.", error);
        Assert.False(db.Users.IgnoreQueryFilters().First(u => u.Id == target.Id).IsDeleted);
    }

    [Fact]
    public async Task SoftDeleteAsync_soft_deletes_with_valid_password()
    {
        await using var db = TestDb.Create();
        var admin = TestDb.AddUser(db, "admin@test.local", UserRole.Admin);
        var target = TestDb.AddUser(db, "target@test.local", UserRole.Requester);
        var svc = new UserAdminService(db);

        var error = await svc.SoftDeleteAsync(target.Id, admin.Id, TestDb.Password, CancellationToken.None);

        Assert.Null(error);
        Assert.True(db.Users.IgnoreQueryFilters().First(u => u.Id == target.Id).IsDeleted);
    }
}
