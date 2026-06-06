using GestaoChamados.Application.Dtos;
using GestaoChamados.Domain.Entities;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Infrastructure.Data;
using GestaoChamados.Infrastructure.Security;
using GestaoChamados.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestaoChamados.Api.Controllers;

[ApiController]
[Route("api/v1/tickets/{id:guid}/comments")]
[Authorize]
public class TicketCommentsController(AppDbContext db, TicketService tickets) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TicketDetailDto>> Create(Guid id, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        var features = HttpContext.GetFeatures();
        var ticket = await tickets.GetAsync(id, user, features, ct);
        if (ticket is null) return NotFound();

        db.TicketComments.Add(new TicketComment
        {
            Id = Guid.NewGuid(),
            TicketId = id,
            AuthorId = user.Id,
            Content = request.Content
        });
        await db.SaveChangesAsync(ct);

        var detail = await tickets.GetAsync(id, user, features, ct);
        return detail is null ? NotFound() : Ok(detail);
    }
}

[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController(AppDbContext db, UserAdminService users) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> List(CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.UserManagement, "Gestão de usuários disponível apenas no cenário Completo.");
        var list = await db.Users.IgnoreQueryFilters().OrderBy(u => u.Name)
            .Select(u => new
            {
                id = u.Id,
                name = u.Name,
                email = u.Email,
                role = u.Role.ToString(),
                demoScenario = u.DemoScenario.ToString(),
                isDeleted = u.IsDeleted,
                createdAt = u.CreatedAt
            }).ToListAsync(ct);
        return Ok(list);
    }

    [HttpGet("assignees")]
    public async Task<ActionResult<IReadOnlyList<AssigneeOptionDto>>> Assignees(CancellationToken ct)
    {
        var current = HttpContext.GetCurrentUser();
        if (current.Role is not (UserRole.Admin or UserRole.Attendant))
            return Forbid();

        return Ok(await users.ListAssigneesAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<object>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.UserManagement, "Gestão de usuários disponível apenas no cenário Completo.");
        if (HttpContext.GetCurrentUser().Role != UserRole.Admin)
            return Forbid();

        var (user, error) = await users.CreateAsync(request, ct);
        if (error is not null)
            return BadRequest(new { message = error });

        return Created($"/api/v1/users/{user!.Id}", MapUser(user));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<object>> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.UserManagement, "Gestão de usuários disponível apenas no cenário Completo.");
        var current = HttpContext.GetCurrentUser();
        if (current.Role != UserRole.Admin)
            return Forbid();

        var (user, error) = await users.UpdateAsync(id, current.Id, request, ct);
        if (error is not null)
        {
            if (error is "Usuário não encontrado.")
                return NotFound(new { message = error });
            return BadRequest(new { message = error });
        }

        return Ok(MapUser(user!));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> SoftDelete(Guid id, [FromBody] DeleteUserRequest request, CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.UserManagement, "Gestão de usuários disponível apenas no cenário Completo.");
        var current = HttpContext.GetCurrentUser();
        if (current.Role != UserRole.Admin)
            return Forbid();

        var error = await users.SoftDeleteAsync(id, current.Id, request.CurrentPassword, ct);
        if (error is null)
            return NoContent();

        if (error is "Usuário não encontrado.")
            return NotFound(new { message = error });

        return BadRequest(new { message = error });
    }

    private static object MapUser(User u) => new
    {
        id = u.Id,
        name = u.Name,
        email = u.Email,
        role = u.Role.ToString(),
        demoScenario = u.DemoScenario.ToString(),
        isDeleted = u.IsDeleted,
        createdAt = u.CreatedAt
    };
}

[ApiController]
[Route("api/v1/dashboard/stats")]
[Authorize]
public class DashboardStatsController(DashboardService dashboard) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(CancellationToken ct)
    {
        var user = HttpContext.GetCurrentUser();
        var features = HttpContext.GetFeatures();
        var dto = await dashboard.GetAsync(user, features, ct);
        return Ok(new
        {
            openTickets = dto.Open,
            inProgressTickets = dto.InAnalysis + dto.InProgress,
            resolvedThisMonth = dto.ResolvedThisMonth,
            overdueTickets = dto.Overdue,
            ticketsByStatus = dto.ByStatus,
            ticketsByPriority = dto.ByPriority
        });
    }
}

[ApiController]
[Route("api/v1/settings/sla")]
[Authorize]
public class SettingsSlaController(SlaService sla) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.SlaConfiguration, "SLA disponível apenas no cenário Completo.");
        var items = await sla.GetSettingsAsync(ct);
        return Ok(items.Select(MapSlaSetting));
    }

    [HttpPut]
    public async Task<ActionResult<object>> Put([FromBody] List<SlaSettingUpsertDto> settings, CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.SlaConfiguration, "SLA disponível apenas no cenário Completo.");
        if (settings is null || settings.Count == 0)
            return BadRequest(new { message = "Lista de SLA inválida." });

        var mapped = new List<SlaSettingDto>(settings.Count);
        foreach (var setting in settings)
        {
            var hours = setting.ResponseHours ?? setting.ResolutionHours ?? setting.Hours;
            if (setting.ResponseHours.HasValue && setting.ResolutionHours.HasValue)
                hours = Math.Max(setting.ResponseHours.Value, setting.ResolutionHours.Value);

            if (!hours.HasValue || hours <= 0)
                return BadRequest(new { message = $"Horas de SLA inválidas para prioridade {setting.Priority}." });

            mapped.Add(new SlaSettingDto(setting.Priority, hours.Value));
        }

        await sla.UpdateSettingsAsync(mapped, ct);
        var updated = await sla.GetSettingsAsync(ct);
        return Ok(updated.Select(MapSlaSetting));
    }

    private static object MapSlaSetting(SlaSettingDto setting) => new
    {
        priority = setting.Priority.ToString(),
        responseHours = setting.Hours,
        resolutionHours = setting.Hours
    };
}

[ApiController]
[Route("api/v1/settings/ticket-categories")]
[Authorize]
public class SettingsTicketCategoriesController(TicketCategoryService categories) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TicketCategoryAdminItemDto>>> List(CancellationToken ct)
    {
        if (HttpContext.GetCurrentUser().Role != UserRole.Admin)
            return Forbid();
        return Ok(await categories.ListAllAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<TicketCategoryAdminItemDto>> Create(
        [FromBody] CreateTicketCategoryRequest request,
        CancellationToken ct)
    {
        if (HttpContext.GetCurrentUser().Role != UserRole.Admin)
            return Forbid();

        var (item, error) = await categories.CreateAsync(request, ct);
        if (error is not null)
            return BadRequest(new { message = error });
        return Created($"/api/v1/settings/ticket-categories/{item!.Id}", item);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TicketCategoryAdminItemDto>> Update(
        Guid id,
        [FromBody] UpdateTicketCategoryRequest request,
        CancellationToken ct)
    {
        if (HttpContext.GetCurrentUser().Role != UserRole.Admin)
            return Forbid();

        var (item, error) = await categories.UpdateAsync(id, request, ct);
        if (error is not null)
        {
            if (error == "Categoria não encontrada.")
                return NotFound(new { message = error });
            return BadRequest(new { message = error });
        }

        return Ok(item);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (HttpContext.GetCurrentUser().Role != UserRole.Admin)
            return Forbid();

        var error = await categories.DeleteAsync(id, ct);
        if (error is not null)
        {
            if (error == "Categoria não encontrada.")
                return NotFound(new { message = error });
            return BadRequest(new { message = error });
        }

        return NoContent();
    }
}

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public class ReportsController(ReportService reports) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<ActionResult<ReportsOverviewDto>> Overview(CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.Reports, "Relatórios não disponíveis no cenário Essencial.");
        var user = HttpContext.GetCurrentUser();
        return Ok(await reports.GetOverviewAsync(user, ct));
    }
}

[ApiController]
[Route("api/v1/tickets/{id:guid}/attachments")]
[Authorize]
public class AttachmentsController(AppDbContext db) : ControllerBase
{
    private const long MaxBytes = 10 * 1024 * 1024;

    [HttpPost]
    public async Task<IActionResult> Upload(Guid id, IFormFile file, CancellationToken ct)
    {
        HttpContext.EnsureFeature(f => f.Attachments, "Anexos não disponíveis neste cenário.");
        if (file.Length == 0 || file.Length > MaxBytes)
            return BadRequest(new { message = "Arquivo inválido ou maior que 10 MB." });

        var allowed = new[] { "application/pdf", "image/png", "image/jpeg", "image/jpg" };
        if (!allowed.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Tipo de arquivo não permitido." });

        var user = HttpContext.GetCurrentUser();
        var ticket = await db.Tickets
            .Where(t => t.Id == id)
            .Select(t => new { t.Id, t.RequesterId, t.AssigneeId, t.Status })
            .FirstOrDefaultAsync(ct);
        if (ticket is null) return NotFound();

        var canAccess = user.Role switch
        {
            UserRole.Admin => true,
            UserRole.Attendant => ticket.AssigneeId == user.Id || ticket.Status == TicketStatus.Open,
            UserRole.Requester => ticket.RequesterId == user.Id,
            _ => false
        };
        if (!canAccess) return NotFound();

        var canModify = user.Role switch
        {
            UserRole.Admin => true,
            UserRole.Attendant => ticket.AssigneeId == user.Id || ticket.Status == TicketStatus.Open,
            UserRole.Requester => ticket.RequesterId == user.Id && ticket.Status is TicketStatus.Open or TicketStatus.WaitingClient,
            _ => false
        };
        if (!canModify) return Forbid();

        var originalFileName = file.FileName;
        var safeFileName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeFileName))
            return BadRequest(new { message = "Nome de arquivo inválido." });

        var dir = Path.Combine(Directory.GetCurrentDirectory(), "uploads", id.ToString());
        Directory.CreateDirectory(dir);
        var extension = Path.GetExtension(safeFileName);
        var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(dir, uniqueFileName);
        await using (var stream = System.IO.File.Create(path))
            await file.CopyToAsync(stream, ct);

        db.TicketAttachments.Add(new TicketAttachment
        {
            Id = Guid.NewGuid(),
            TicketId = id,
            UploadedById = user.Id,
            FileName = originalFileName,
            ContentType = file.ContentType,
            SizeBytes = file.Length,
            StoragePath = path
        });
        await db.SaveChangesAsync(ct);
        return Ok();
    }
}
