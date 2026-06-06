using GestaoChamados.Infrastructure.Configuration;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace GestaoChamados.Infrastructure.Services;

public class EmailService(IConfiguration config, ILogger<EmailService> logger)
{
    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        var smtp = SmtpSettings.FromConfiguration(config);

        if (!smtp.IsConfigured)
        {
            logger.LogInformation(
                "Email demo (SMTP não configurado) → {To} | {Subject}: {Body}",
                to, subject, body);
            return;
        }

        try
        {
            var message = BuildMessage(smtp, to, subject, body);
            using var client = new SmtpClient();
            var secure = smtp.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
            await client.ConnectAsync(smtp.Host, smtp.Port, secure, ct);

            if (!string.IsNullOrWhiteSpace(smtp.User))
                await client.AuthenticateAsync(smtp.User, smtp.Password, ct);

            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
            logger.LogInformation("Email enviado via SMTP → {To} | {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha SMTP ao enviar para {To}; conteúdo registrado no log", to);
            logger.LogInformation("Email fallback log → {To} | {Subject}: {Body}", to, subject, body);
        }
    }

    private static MimeMessage BuildMessage(SmtpSettings smtp, string to, string subject, string body)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(smtp.From));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("text/plain") { Text = body };
        return message;
    }
}
