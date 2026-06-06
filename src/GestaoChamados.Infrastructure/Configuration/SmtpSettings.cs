using Microsoft.Extensions.Configuration;

namespace GestaoChamados.Infrastructure.Configuration;

public sealed class SmtpSettings
{
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 587;
    public string User { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string From { get; init; } = "noreply@demo.local";
    public bool UseSsl { get; init; } = true;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);

    public static SmtpSettings FromConfiguration(IConfiguration config) => new()
    {
        Host = config["Smtp:Host"] ?? string.Empty,
        Port = int.TryParse(config["Smtp:Port"], out var port) ? port : 587,
        User = config["Smtp:User"] ?? string.Empty,
        Password = config["Smtp:Password"] ?? string.Empty,
        From = config["Smtp:From"] ?? "noreply@demo.local",
        UseSsl = !bool.TryParse(config["Smtp:UseSsl"], out var useSsl) || useSsl
    };
}
