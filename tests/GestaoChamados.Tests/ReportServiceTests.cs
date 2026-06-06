using GestaoChamados.Domain.Enums;
using GestaoChamados.Infrastructure.Data;
using GestaoChamados.Infrastructure.Security;
using GestaoChamados.Infrastructure.Services;

namespace GestaoChamados.Tests;

public class ReportServiceTests
{
    [Fact]
    public async Task GetOverviewAsync_requester_sees_only_own_tickets()
    {
        await using var db = TestDb.Create();
        var requester = TestDb.AddUser(db, "req@test.local", UserRole.Requester);
        var other = TestDb.AddUser(db, "other@test.local", UserRole.Requester);
        TestDb.AddTicket(db, requester, title: "Meu chamado");
        TestDb.AddTicket(db, other, title: "Chamado alheio");

        var svc = new ReportService(db);
        var overview = await svc.GetOverviewAsync(
            new UserClaims(requester.Id, requester.Email, requester.Name, requester.Role, requester.DemoScenario),
            CancellationToken.None);

        Assert.Single(overview.Clients);
        Assert.Equal(1, overview.Clients[0].TotalCount);
        Assert.Empty(overview.Analysts);
    }

    [Fact]
    public async Task GetOverviewAsync_attendant_sees_only_assigned_tickets()
    {
        await using var db = TestDb.Create();
        var attendant = TestDb.AddUser(db, "att@test.local", UserRole.Attendant);
        var otherAtt = TestDb.AddUser(db, "att2@test.local", UserRole.Attendant);
        var requester = TestDb.AddUser(db, "req@test.local", UserRole.Requester);

        TestDb.AddTicket(db, requester, title: "Atribuido", assignee: attendant);
        TestDb.AddTicket(db, requester, title: "De outro", assignee: otherAtt);
        TestDb.AddTicket(db, requester, title: "Aberto sem dono", status: TicketStatus.Open);

        var svc = new ReportService(db);
        var overview = await svc.GetOverviewAsync(
            new UserClaims(attendant.Id, attendant.Email, attendant.Name, attendant.Role, attendant.DemoScenario),
            CancellationToken.None);

        Assert.Single(overview.Clients);
        Assert.Equal(1, overview.Clients[0].TotalCount);
        Assert.Single(overview.Analysts);
        Assert.Equal(1, overview.Analysts[0].TotalCount);
    }

    [Fact]
    public async Task GetOverviewAsync_admin_groups_clients_by_document()
    {
        await using var db = TestDb.Create();
        var attendant = TestDb.AddUser(db, "att@test.local", UserRole.Attendant);

        var req1 = TestDb.AddUser(db, "req1@test.local", UserRole.Requester);
        req1.ClientDocumentType = ClientDocumentType.Cnpj;
        req1.ClientDocumentNumber = "11.111.111/0001-11";
        req1.OrganizationName = "Empresa A";

        var req2 = TestDb.AddUser(db, "req2@test.local", UserRole.Requester);
        req2.ClientDocumentType = ClientDocumentType.Cnpj;
        req2.ClientDocumentNumber = "11.111.111/0001-11";
        req2.OrganizationName = "Empresa A Filial";

        await db.SaveChangesAsync();

        TestDb.AddTicket(db, req1, assignee: attendant);
        TestDb.AddTicket(db, req2, assignee: attendant);

        var admin = TestDb.AddUser(db, "admin@test.local", UserRole.Admin);
        var svc = new ReportService(db);
        var overview = await svc.GetOverviewAsync(
            new UserClaims(admin.Id, admin.Email, admin.Name, admin.Role, admin.DemoScenario),
            CancellationToken.None);

        Assert.Single(overview.Clients);
        Assert.Equal(2, overview.Clients[0].TotalCount);
        Assert.Equal("11.111.111/0001-11", overview.Clients[0].DocumentNumber);
    }
}
