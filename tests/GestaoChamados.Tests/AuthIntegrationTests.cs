using System.Net.Http.Headers;
using System.Net.Http.Json;
using GestaoChamados.Infrastructure.Data;
using GestaoChamados.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoChamados.Tests;

public class AuthIntegrationTests : IClassFixture<GestaoChamadosWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly GestaoChamadosWebApplicationFactory _factory;

    public AuthIntegrationTests(GestaoChamadosWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_returns_token_for_demo_admin()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin.completo@demo.local",
            password = DemoDataSeeder.DemoPassword
        });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginPayload>();
        Assert.False(string.IsNullOrWhiteSpace(body?.Token));
    }

    [Fact]
    public async Task Login_rejects_invalid_password()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin.completo@demo.local",
            password = "wrong"
        });

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_returns_user_after_login()
    {
        var token = await LoginAsync("admin.completo@demo.local");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/v1/auth/me");
        response.EnsureSuccessStatusCode();
        var me = await response.Content.ReadFromJsonAsync<MePayload>();
        Assert.Equal("admin.completo@demo.local", me?.Email);
    }

    [Fact]
    public async Task Forgot_and_reset_password_allows_login_with_new_password()
    {
        const string email = "solicitante.completo@demo.local";
        const string newPassword = "NewDemo@456";

        var forgot = await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email });
        forgot.EnsureSuccessStatusCode();

        string resetToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            resetToken = await db.PasswordResetTokens
                .OrderByDescending(t => t.ExpiresAt)
                .Select(t => t.Token)
                .FirstAsync();
        }

        var reset = await _client.PostAsJsonAsync("/api/v1/auth/reset-password", new
        {
            token = resetToken,
            newPassword
        });
        reset.EnsureSuccessStatusCode();

        var login = await _client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = newPassword });
        login.EnsureSuccessStatusCode();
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
    private sealed record MePayload(string Email);
}
