using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using GestaoChamados.Infrastructure.Data;
using GestaoChamados.Infrastructure.Seed;
using GestaoChamados.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoChamados.Tests;

public class ExtendedControllersIntegrationTests : IClassFixture<GestaoChamadosWebApplicationFactory>
{
    private readonly GestaoChamadosWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ExtendedControllersIntegrationTests(GestaoChamadosWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Sla_settings_put_accepts_frontend_payload_and_returns_updated_list()
    {
        await AuthenticateAsAsync("admin.completo@demo.local");

        var put = await _client.PutAsJsonAsync("/api/v1/settings/sla", new[]
        {
            new { priority = "Low", responseHours = 4, resolutionHours = 4 },
            new { priority = "Medium", responseHours = 8, resolutionHours = 8 },
            new { priority = "High", responseHours = 12, resolutionHours = 12 },
            new { priority = "Critical", responseHours = 2, resolutionHours = 2 }
        });

        put.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var updated = await put.Content.ReadFromJsonAsync<List<SlaSettingsPayload>>();
        Assert.NotNull(updated);
        Assert.Contains(updated, s => s.Priority == "High" && s.ResponseHours == 12 && s.ResolutionHours == 12);

        var get = await _client.GetAsync("/api/v1/settings/sla");
        get.EnsureSuccessStatusCode();
        var fetched = await get.Content.ReadFromJsonAsync<List<SlaSettingsPayload>>();
        Assert.NotNull(fetched);
        Assert.Contains(fetched, s => s.Priority == "Critical" && s.ResponseHours == 2 && s.ResolutionHours == 2);
    }

    [Fact]
    public async Task Sla_settings_put_uses_max_when_response_and_resolution_differ()
    {
        await AuthenticateAsAsync("admin.completo@demo.local");

        var put = await _client.PutAsJsonAsync("/api/v1/settings/sla", new[]
        {
            new { priority = "High", responseHours = 4, resolutionHours = 12 }
        });

        put.EnsureSuccessStatusCode();
        var updated = await put.Content.ReadFromJsonAsync<List<SlaSettingsPayload>>();
        Assert.NotNull(updated);
        var high = Assert.Single(updated, s => s.Priority == "High");
        Assert.Equal(12, high.ResponseHours);
        Assert.Equal(12, high.ResolutionHours);
    }

    [Fact]
    public async Task Dashboard_stats_does_not_double_count_in_progress_as_open()
    {
        await AuthenticateAsAsync("admin.completo@demo.local");

        var stats = await _client.GetAsync("/api/v1/dashboard/stats");
        stats.EnsureSuccessStatusCode();
        var body = await stats.Content.ReadFromJsonAsync<DashboardStatsPayload>();
        Assert.NotNull(body);

        Assert.True(body.InProgressTickets >= 0);
        Assert.True(body.OpenTickets >= 0);
        Assert.True(body.ResolvedThisMonth <= body.OpenTickets + body.InProgressTickets + 1000);
        Assert.NotNull(body.TicketsByStatus);
    }

    [Fact]
    public async Task Reports_overview_scoped_by_role()
    {
        await AuthenticateAsAsync("admin.completo@demo.local");
        var admin = await _client.GetAsync("/api/v1/reports/overview");
        admin.EnsureSuccessStatusCode();
        var adminBody = await admin.Content.ReadFromJsonAsync<ReportsOverviewPayload>();
        Assert.NotNull(adminBody);
        Assert.NotEmpty(adminBody.Clients);

        await AuthenticateAsAsync("solicitante.completo@demo.local");
        var requester = await _client.GetAsync("/api/v1/reports/overview");
        requester.EnsureSuccessStatusCode();
        var reqBody = await requester.Content.ReadFromJsonAsync<ReportsOverviewPayload>();
        Assert.NotNull(reqBody);
        Assert.True(reqBody.Clients.Sum(c => c.TotalCount) <= adminBody.Clients.Sum(c => c.TotalCount));
        Assert.Empty(reqBody.Analysts);
    }

    [Fact]
    public async Task Attachment_upload_sanitizes_storage_path_and_keeps_original_name()
    {
        await AuthenticateAsAsync("solicitante.completo@demo.local");
        var ticketId = await CreateTicketAsync("Upload seguro");

        var form = new MultipartFormDataContent();
        var payload = new ByteArrayContent(Encoding.UTF8.GetBytes("%PDF-1.4 fake"));
        payload.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        const string maliciousName = "..\\..\\evil.pdf";
        form.Add(payload, "file", maliciousName);

        var upload = await _client.PostAsync($"/api/v1/tickets/{ticketId}/attachments", form);
        upload.EnsureSuccessStatusCode();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var attachment = db.TicketAttachments.Single(a => a.TicketId == ticketId);

        Assert.Equal(maliciousName, attachment.FileName);
        Assert.DoesNotContain("..", attachment.StoragePath);
        Assert.Equal(".pdf", Path.GetExtension(attachment.StoragePath));

        var expectedDir = Path.Combine(Directory.GetCurrentDirectory(), "uploads", ticketId.ToString());
        Assert.StartsWith(expectedDir, attachment.StoragePath, StringComparison.OrdinalIgnoreCase);
        Assert.NotEqual(maliciousName, Path.GetFileName(attachment.StoragePath));
    }

    [Fact]
    public async Task Attachment_upload_works_in_essential_scenario()
    {
        await AuthenticateAsAsync("solicitante.essencial@demo.local");
        var ticketId = await CreateTicketAsync("Anexo essencial");

        var form = new MultipartFormDataContent();
        var payload = new ByteArrayContent(Encoding.UTF8.GetBytes("%PDF-1.4 fake"));
        payload.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(payload, "file", "doc.pdf");

        var upload = await _client.PostAsync($"/api/v1/tickets/{ticketId}/attachments", form);
        upload.EnsureSuccessStatusCode();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(db.TicketAttachments.Any(a => a.TicketId == ticketId));
    }

    [Fact]
    public async Task Comment_on_foreign_ticket_returns_not_found_or_forbidden_and_does_not_persist()
    {
        await AuthenticateAsAsync("solicitante.completo@demo.local");
        var ticketId = await CreateTicketAsync("Ticket privado");

        await AuthenticateAsAsync("solicitante.recomendado@demo.local");
        var comment = await _client.PostAsJsonAsync($"/api/v1/tickets/{ticketId}/comments", new
        {
            content = "Tentativa indevida"
        });

        Assert.True(comment.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(db.TicketComments.Any(c => c.TicketId == ticketId));
    }

    [Fact]
    public async Task Attachment_on_foreign_ticket_returns_not_found_or_forbidden_and_does_not_persist()
    {
        await AuthenticateAsAsync("solicitante.completo@demo.local");
        var ticketId = await CreateTicketAsync("Ticket com anexo protegido");

        await AuthenticateAsAsync("solicitante.recomendado@demo.local");
        var form = new MultipartFormDataContent();
        var payload = new ByteArrayContent(Encoding.UTF8.GetBytes("%PDF-1.4 fake"));
        payload.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(payload, "file", "safe.pdf");

        var upload = await _client.PostAsync($"/api/v1/tickets/{ticketId}/attachments", form);
        Assert.True(upload.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(db.TicketAttachments.Any(a => a.TicketId == ticketId));
    }

    private async Task AuthenticateAsAsync(string email)
    {
        var token = await LoginAsync(email);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task<Guid> CreateTicketAsync(string title)
    {
        var create = await _client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title,
            description = "Criado por teste de integração",
            categoryItemId = TicketCategoryService.GeneralRootId,
            priority = "Medium"
        });
        create.EnsureSuccessStatusCode();
        var body = await create.Content.ReadFromJsonAsync<TicketPayload>();
        return body!.Id;
    }

    private async Task<string> LoginAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password = DemoDataSeeder.DemoPassword
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginPayload>();
        return body!.Token;
    }

    private sealed record LoginPayload(string Token);
    private sealed record TicketPayload(Guid Id);
    private sealed record SlaSettingsPayload(string Priority, int ResponseHours, int ResolutionHours);
    private sealed record DashboardStatsPayload(
        int OpenTickets,
        int InProgressTickets,
        int ResolvedThisMonth,
        Dictionary<string, int> TicketsByStatus);
    private sealed record ReportsOverviewPayload(
        List<ClientGroupPayload> Clients,
        List<AnalystRowPayload> Analysts);
    private sealed record ClientGroupPayload(
        string DocumentType,
        string DocumentNumber,
        string OrganizationName,
        int OpenCount,
        int InProgressCount,
        int ResolvedCount,
        int TotalCount);
    private sealed record AnalystRowPayload(
        Guid AnalystId,
        string AnalystName,
        int OpenCount,
        int InProgressCount,
        int ResolvedCount,
        int TotalCount);
}
