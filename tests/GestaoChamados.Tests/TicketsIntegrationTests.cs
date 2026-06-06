using System.Net.Http.Headers;
using System.Net.Http.Json;
using GestaoChamados.Infrastructure.Seed;
using GestaoChamados.Infrastructure.Services;

namespace GestaoChamados.Tests;

public class TicketsIntegrationTests : IClassFixture<GestaoChamadosWebApplicationFactory>
{
    private readonly HttpClient _client;

    public TicketsIntegrationTests(GestaoChamadosWebApplicationFactory factory) =>
        _client = factory.CreateClient();

    [Fact]
    public async Task Create_and_list_ticket_as_requester()
    {
        var token = await LoginAsync("solicitante.completo@demo.local");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var create = await _client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title = "Teste integração",
            description = "Chamado criado pelo teste",
            categoryItemId = TicketCategoryService.GeneralRootId,
            priority = "Medium"
        });
        create.EnsureSuccessStatusCode();

        var list = await _client.GetAsync("/api/v1/tickets?search=integração");
        list.EnsureSuccessStatusCode();
        var tickets = await list.Content.ReadFromJsonAsync<List<TicketPayload>>();
        Assert.NotNull(tickets);
        Assert.Contains(tickets, t => t.Title.Contains("integração"));
    }

    [Fact]
    public async Task List_supports_category_filter()
    {
        var token = await LoginAsync("admin.completo@demo.local");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/v1/tickets?category=System");
        response.EnsureSuccessStatusCode();
        var tickets = await response.Content.ReadFromJsonAsync<List<TicketPayload>>();
        Assert.NotNull(tickets);
        Assert.All(tickets, t => Assert.Equal("System", t.Category));
    }

    [Fact]
    public async Task Public_create_does_not_require_auth()
    {
        _client.DefaultRequestHeaders.Authorization = null;
        var email = $"public.{Guid.NewGuid():N}@example.com";

        var response = await _client.PostAsJsonAsync("/api/v1/tickets/public", new
        {
            title = "Chamado portal",
            description = "Abertura externa",
            categoryItemId = TicketCategoryService.GeneralRootId,
            priority = "Low",
            contactName = "Cliente Portal",
            contactEmail = email,
            contactPhone = "11988887777"
        });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<PublicTicketPayload>();
        Assert.NotNull(body);
        Assert.True(body!.Number > 0);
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
    private sealed record TicketPayload(string Title, string Category);
    private sealed record PublicTicketPayload(int Number, Guid Id, string Message);
}
