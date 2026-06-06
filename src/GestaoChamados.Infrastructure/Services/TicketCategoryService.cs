using GestaoChamados.Application.Dtos;
using GestaoChamados.Domain.Entities;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GestaoChamados.Infrastructure.Services;

public class TicketCategoryService(AppDbContext db)
{
    public static readonly Guid AccessRootId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SystemRootId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid InfrastructureRootId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid GeneralRootId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    public async Task<IReadOnlyList<TicketCategoryTreeItemDto>> GetActiveTreeAsync(CancellationToken ct = default)
    {
        var items = await db.TicketCategoryDefinitions
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);

        var byParent = items.ToLookup(i => i.ParentId);
        IReadOnlyList<TicketCategoryTreeItemDto> Map(Guid? parentId) =>
            byParent[parentId]
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Name)
                .Select(x => new TicketCategoryTreeItemDto(
                    x.Id,
                    x.Name,
                    x.DefaultPriority,
                    x.SortOrder,
                    Map(x.Id)))
                .ToList();

        return Map(null);
    }

    public async Task<IReadOnlyList<TicketCategoryAdminItemDto>> ListAllAsync(CancellationToken ct = default)
    {
        var items = await db.TicketCategoryDefinitions
            .AsNoTracking()
            .OrderBy(c => c.ParentId.HasValue)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.DefaultPriority,
                c.ParentId,
                ParentName = c.Parent != null ? c.Parent.Name : null,
                c.SortOrder,
                c.IsActive
            })
            .ToListAsync(ct);

        return items.Select(c => new TicketCategoryAdminItemDto(
            c.Id,
            c.Name,
            c.DefaultPriority,
            c.ParentId,
            c.ParentName,
            c.SortOrder,
            c.IsActive)).ToList();
    }

    public async Task<(TicketCategoryAdminItemDto? Item, string? Error)> CreateAsync(CreateTicketCategoryRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (null, "Nome da categoria é obrigatório.");

        if (request.ParentId.HasValue)
        {
            var parent = await db.TicketCategoryDefinitions.FirstOrDefaultAsync(c => c.Id == request.ParentId.Value, ct);
            if (parent is null || !parent.IsActive)
                return (null, "Categoria pai inválida.");
            if (parent.ParentId.HasValue)
                return (null, "Subcategorias não podem ter filhos.");
        }

        var duplicate = await db.TicketCategoryDefinitions.AnyAsync(c =>
            c.ParentId == request.ParentId &&
            c.IsActive &&
            c.Name.ToLower() == name.ToLower(), ct);
        if (duplicate)
            return (null, "Já existe uma categoria ativa com este nome.");

        var entity = new TicketCategoryDefinition
        {
            Id = Guid.NewGuid(),
            Name = name,
            DefaultPriority = request.DefaultPriority,
            ParentId = request.ParentId,
            SortOrder = request.SortOrder,
            IsActive = true
        };

        db.TicketCategoryDefinitions.Add(entity);
        await db.SaveChangesAsync(ct);
        return (await GetAdminItemAsync(entity.Id, ct), null);
    }

    public async Task<(TicketCategoryAdminItemDto? Item, string? Error)> UpdateAsync(
        Guid id,
        UpdateTicketCategoryRequest request,
        CancellationToken ct = default)
    {
        var item = await db.TicketCategoryDefinitions.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (item is null)
            return (null, "Categoria não encontrada.");

        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (null, "Nome da categoria é obrigatório.");

        if (request.ParentId == id)
            return (null, "Categoria não pode ser pai de si mesma.");

        if (request.ParentId.HasValue)
        {
            var parent = await db.TicketCategoryDefinitions.FirstOrDefaultAsync(c => c.Id == request.ParentId.Value, ct);
            if (parent is null || !parent.IsActive)
                return (null, "Categoria pai inválida.");

            if (parent.ParentId.HasValue)
                return (null, "Subcategorias não podem ter filhos.");
        }

        var duplicate = await db.TicketCategoryDefinitions.AnyAsync(c =>
            c.Id != id &&
            c.ParentId == request.ParentId &&
            c.IsActive &&
            c.Name.ToLower() == name.ToLower(), ct);
        if (duplicate)
            return (null, "Já existe uma categoria ativa com este nome.");

        item.Name = name;
        item.DefaultPriority = request.DefaultPriority;
        item.ParentId = request.ParentId;
        item.SortOrder = request.SortOrder;
        item.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

        return (await GetAdminItemAsync(item.Id, ct), null);
    }

    public async Task<string?> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var item = await db.TicketCategoryDefinitions.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (item is null)
            return "Categoria não encontrada.";

        item.IsActive = false;
        var children = await db.TicketCategoryDefinitions.Where(c => c.ParentId == id).ToListAsync(ct);
        foreach (var child in children)
            child.IsActive = false;

        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<(TicketCategoryDefinition? Item, TicketCategory RootCategory)> ResolveLeafAndLegacyCategoryAsync(Guid categoryItemId, CancellationToken ct = default)
    {
        var item = await db.TicketCategoryDefinitions
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == categoryItemId && c.IsActive, ct);
        if (item is null)
            return (null, TicketCategory.General);

        var rootId = item.ParentId;
        if (!rootId.HasValue)
            rootId = item.Id;

        if (item.ParentId.HasValue)
        {
            var parent = await db.TicketCategoryDefinitions.AsNoTracking().FirstOrDefaultAsync(c => c.Id == item.ParentId.Value, ct);
            if (parent is not null)
                rootId = parent.Id;
        }

        var legacy = rootId switch
        {
            var id when id == AccessRootId => TicketCategory.Access,
            var id when id == SystemRootId => TicketCategory.System,
            var id when id == InfrastructureRootId => TicketCategory.Infrastructure,
            _ => TicketCategory.General
        };
        return (item, legacy);
    }

    private async Task<TicketCategoryAdminItemDto?> GetAdminItemAsync(Guid id, CancellationToken ct)
    {
        return await db.TicketCategoryDefinitions
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new TicketCategoryAdminItemDto(
                c.Id,
                c.Name,
                c.DefaultPriority,
                c.ParentId,
                c.Parent != null ? c.Parent.Name : null,
                c.SortOrder,
                c.IsActive))
            .FirstOrDefaultAsync(ct);
    }
}
