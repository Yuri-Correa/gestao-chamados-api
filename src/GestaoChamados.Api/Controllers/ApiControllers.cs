using GestaoChamados.Application.Dtos;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Infrastructure.Data;
using GestaoChamados.Infrastructure.Seed;
using GestaoChamados.Infrastructure.Security;
using GestaoChamados.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestaoChamados.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request, ct);
        return result is null ? Unauthorized(new { message = "Credenciais inválidas." }) : Ok(result);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserMeResponse>> Me(CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        var me = await auth.GetMeAsync(user.Id, ct);
        return me is null ? NotFound() : Ok(me);
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        await auth.ForgotPasswordAsync(request, ct);
        return Ok(new { message = "Se o e-mail existir, enviaremos instruções (demo: veja o log da API)." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var ok = await auth.ResetPasswordAsync(request, ct);
        return ok ? Ok(new { message = "Senha alterada com sucesso." }) : BadRequest(new { message = "Token inválido ou expirado." });
    }

    [HttpGet("demo-accounts")]
    [AllowAnonymous]
    public ActionResult<object> DemoAccounts() => Ok(new
    {
        password = DemoDataSeeder.DemoPassword,
        scenarios = new[]
        {
            new { name = "Essencial", description = "Painel único, sem avisos, PDF, anexos ou SLA", accounts = Accounts("essencial") },
            new { name = "Recomendado", description = "Painéis por perfil, avisos no sistema e PDF", accounts = Accounts("recomendado") },
            new { name = "Completo", description = "Tudo: e-mail, anexos, SLA e privacidade", accounts = Accounts("completo") }
        }
    });

    private static object[] Accounts(string suffix) =>
    [
        new { role = "Administrador", email = $"admin.{suffix}@demo.local" },
        new { role = "Atendente", email = $"atendente.{suffix}@demo.local" },
        new { role = "Solicitante", email = $"solicitante.{suffix}@demo.local" }
    ];
}

[ApiController]
[Route("api/v1/tickets")]
[Authorize]
public class TicketsController(TicketService tickets) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TicketListItemDto>>> List(
        [FromQuery] string? search,
        [FromQuery] TicketCategory? category,
        [FromQuery] Guid? categoryItemId,
        [FromQuery] TicketStatus? status,
        CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        return Ok(await tickets.ListAsync(user, search, category, categoryItemId, status, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TicketDetailDto>> Get(Guid id, CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        var features = HttpContext.GetFeatures();
        var ticket = await tickets.GetAsync(id, user, features, ct);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpPost]
    public async Task<ActionResult<TicketDetailDto>> Create([FromBody] CreateTicketRequest request, CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        var features = HttpContext.GetFeatures();
        try
        {
            var ticket = await tickets.CreateAsync(request, user, features, ct);
            return CreatedAtAction(nameof(Get), new { id = ticket.Id }, ticket);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("public")]
    [AllowAnonymous]
    public async Task<ActionResult<PublicTicketCreatedResponse>> CreatePublic(
        [FromBody] PublicCreateTicketRequest request,
        CancellationToken ct)
    {
        var (result, error) = await tickets.CreatePublicAsync(request, ct);
        if (error is not null)
            return BadRequest(new { message = error });

        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TicketDetailDto>> Update(Guid id, [FromBody] UpdateTicketRequest request, CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        var features = HttpContext.GetFeatures();
        var ticket = await tickets.UpdateAsync(id, request, user, features, ct);
        return ticket is null ? NotFound() : Ok(ticket);
    }
}

[ApiController]
[Route("api/v1/ticket-categories")]
public class TicketCategoriesController(TicketCategoryService categories) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<TicketCategoryTreeItemDto>>> List(CancellationToken ct)
    {
        return Ok(await categories.GetActiveTreeAsync(ct));
    }
}

[ApiController]
[Route("api/v1/dashboard")]
[Authorize]
public class DashboardController(DashboardService dashboard) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        var features = HttpContext.GetFeatures();
        return Ok(await dashboard.GetAsync(user, features, ct));
    }
}

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public class NotificationsController(NotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> List(CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.InAppNotifications, "Notificações não disponíveis no cenário Essencial.");
        var user = HttpContext.GetCurrentUser();
        return Ok(await notifications.ListAsync(user.Id, ct));
    }

    [HttpPost("{id:guid}/read")]
    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.InAppNotifications, "Notificações não disponíveis no cenário Essencial.");
        var user = HttpContext.GetCurrentUser();
        await notifications.MarkReadAsync(id, user.Id, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/privacy")]
public class PrivacyController(AppDbContext db) : ControllerBase
{
    [HttpGet("policy")]
    [AllowAnonymous]
    public async Task<ActionResult<PrivacyPolicyDto>> GetPolicy(CancellationToken ct)
    {
        var policy = await db.PrivacyPolicies.FindAsync([1], ct);
        return policy is null ? NotFound() : Ok(new PrivacyPolicyDto(policy.Content, policy.UpdatedAt));
    }

    [HttpPost("consent")]
    [Authorize]
    public async Task<IActionResult> Consent([FromBody] ConsentRequest request, CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.LgpdConsent, "Consentimento LGPD disponível apenas no cenário Completo.");
        var user = HttpContext.GetCurrentUser();
        var entity = await db.Users.FindAsync([user.Id], ct);
        if (entity is null) return NotFound();
        entity.ConsentGiven = request.Accepted;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
