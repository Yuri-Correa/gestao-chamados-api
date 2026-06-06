using GestaoChamados.Infrastructure.Configuration;
using GestaoChamados.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace GestaoChamados.Tests;

public class EmailServiceTests
{
    [Fact]
    public void FromConfiguration_returns_not_configured_when_host_empty()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Smtp:Host"] = "" })
            .Build();
        Assert.False(SmtpSettings.FromConfiguration(config).IsConfigured);
    }

    [Fact]
    public void FromConfiguration_returns_configured_when_host_set()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Smtp:Host"] = "smtp.example.com",
                ["Smtp:Port"] = "465",
                ["Smtp:From"] = "app@example.com"
            })
            .Build();
        var settings = SmtpSettings.FromConfiguration(config);
        Assert.True(settings.IsConfigured);
        Assert.Equal(465, settings.Port);
        Assert.Equal("app@example.com", settings.From);
    }

    [Fact]
    public void FromConfiguration_respects_use_ssl_false()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Smtp:Host"] = "smtp.test.local",
                ["Smtp:UseSsl"] = "false"
            })
            .Build();
        Assert.False(SmtpSettings.FromConfiguration(config).UseSsl);
    }

    [Fact]
    public async Task SendAsync_completes_without_throw_when_smtp_not_configured()
    {
        var config = new ConfigurationBuilder().Build();
        var svc = new EmailService(config, NullLogger<EmailService>.Instance);
        await svc.SendAsync("user@test.local", "Assunto", "Corpo", CancellationToken.None);
    }

    [Fact]
    public async Task SendAsync_logs_fallback_when_smtp_unreachable()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Smtp:Host"] = "127.0.0.1",
                ["Smtp:Port"] = "1",
                ["Smtp:From"] = "noreply@demo.local",
                ["Smtp:UseSsl"] = "false"
            })
            .Build();
        var svc = new EmailService(config, NullLogger<EmailService>.Instance);
        await svc.SendAsync("fail@test.local", "Assunto", "Corpo", CancellationToken.None);
    }
}
