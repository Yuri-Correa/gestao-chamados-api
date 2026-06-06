using System.Security.Claims;
using System.Text;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Domain.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace GestaoChamados.Infrastructure.Security;

public static class JwtTokenService
{
    public static string Generate(UserClaims user, IConfiguration config)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var features = DemoFeatureFlags.For(user.DemoScenario);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("demo_scenario", user.DemoScenario.ToString()),
            new("feat_notifications", features.InAppNotifications.ToString()),
            new("feat_email", features.EmailNotifications.ToString()),
            new("feat_attachments", features.Attachments.ToString()),
            new("feat_sla", features.SlaOverdue.ToString()),
            new("feat_reports", features.Reports.ToString()),
            new("feat_role_dashboards", features.RoleDashboards.ToString()),
            new("feat_lgpd", features.LgpdConsent.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public record UserClaims(Guid Id, string Email, string Name, UserRole Role, DemoScenario DemoScenario);

public static class HttpContextUserExtensions
{
    public static UserClaims GetCurrentUser(this HttpContext ctx)
    {
        var id = Guid.Parse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var email = ctx.User.FindFirstValue(ClaimTypes.Email)!;
        var name = ctx.User.FindFirstValue(ClaimTypes.Name)!;
        var role = Enum.Parse<UserRole>(ctx.User.FindFirstValue(ClaimTypes.Role)!);
        var scenario = Enum.Parse<DemoScenario>(ctx.User.FindFirstValue("demo_scenario")!);
        return new UserClaims(id, email, name, role, scenario);
    }

    public static FeatureSet GetFeatures(this HttpContext ctx) =>
        DemoFeatureFlags.For(ctx.GetCurrentUser().DemoScenario);

    public static void EnsureFeature(this HttpContext ctx, Func<FeatureSet, bool> predicate, string message)
    {
        if (!predicate(ctx.GetFeatures()))
            throw new UnauthorizedAccessException(message);
    }
}
