using System.Net.Http.Headers;
using System.Net.Http.Json;
using GestaoChamados.Infrastructure.Seed;

namespace GestaoChamados.Tests;

public class UsersIntegrationTests : IClassFixture<GestaoChamadosWebApplicationFactory>
{
    private readonly HttpClient _client;

    public UsersIntegrationTests(GestaoChamadosWebApplicationFactory factory) =>
        _client = factory.CreateClient();

    [Fact]
    public async Task Admin_completo_creates_user()
    {
        var token = await LoginAsync("admin.completo@demo.local");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var email = $"novo.{Guid.NewGuid():N}@demo.local";
        var response = await _client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Usuário Teste",
            email,
            password = "Senha@123",
            role = "Requester",
            demoScenario = "Complete"
        });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<UserPayload>();
        Assert.Equal(email, body?.Email);
    }

    [Fact]
    public async Task Essential_admin_forbidden_on_users_list()
    {
        var token = await LoginAsync("admin.essencial@demo.local");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/v1/users");
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Attendant_can_list_assignees()
    {
        var token = await LoginAsync("atendente.completo@demo.local");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/v1/users/assignees");
        response.EnsureSuccessStatusCode();
        var list = await response.Content.ReadFromJsonAsync<List<AssigneePayload>>();
        Assert.NotNull(list);
        Assert.NotEmpty(list!);
    }

    [Fact]
    public async Task SoftDelete_requires_admin_password()
    {
        var token = await LoginAsync("admin.completo@demo.local");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var email = $"delete.{Guid.NewGuid():N}@demo.local";
        var create = await _client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Usuário Delete",
            email,
            password = "Senha@123",
            role = "Requester",
            demoScenario = "Complete"
        });
        create.EnsureSuccessStatusCode();
        var created = await create.Content.ReadFromJsonAsync<UserIdPayload>();

        var wrongPassword = await _client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/users/{created!.Id}")
        {
            Content = JsonContent.Create(new { currentPassword = "SenhaErrada" })
        });
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, wrongPassword.StatusCode);

        var ok = await _client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/users/{created.Id}")
        {
            Content = JsonContent.Create(new { currentPassword = DemoDataSeeder.DemoPassword })
        });
        Assert.Equal(System.Net.HttpStatusCode.NoContent, ok.StatusCode);
    }

    [Fact]
    public async Task Update_requires_admin_password()
    {
        var token = await LoginAsync("admin.completo@demo.local");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var email = $"update.{Guid.NewGuid():N}@demo.local";
        var create = await _client.PostAsJsonAsync("/api/v1/users", new
        {
            name = "Usuário Update",
            email,
            password = "Senha@123",
            role = "Requester",
            demoScenario = "Complete"
        });
        create.EnsureSuccessStatusCode();
        var created = await create.Content.ReadFromJsonAsync<UserIdPayload>();

        var wrongPassword = await _client.PutAsJsonAsync($"/api/v1/users/{created!.Id}", new
        {
            name = "Nome Alterado",
            email,
            role = "Requester",
            demoScenario = "Complete",
            reactivate = false,
            currentPassword = "SenhaErrada"
        });
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, wrongPassword.StatusCode);

        var ok = await _client.PutAsJsonAsync($"/api/v1/users/{created.Id}", new
        {
            name = "Nome Alterado",
            email,
            role = "Requester",
            demoScenario = "Complete",
            reactivate = false,
            currentPassword = DemoDataSeeder.DemoPassword
        });
        ok.EnsureSuccessStatusCode();
        var body = await ok.Content.ReadFromJsonAsync<UserPayload>();
        Assert.Equal("Nome Alterado", body!.Name);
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
    private sealed record UserPayload(string Name, string Email);
    private sealed record UserIdPayload(Guid Id);
    private sealed record AssigneePayload(Guid Id, string Name);
}
