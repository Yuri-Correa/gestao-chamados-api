using GestaoChamados.Domain.Entities;
using GestaoChamados.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestaoChamados.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketCategoryDefinition> TicketCategoryDefinitions => Set<TicketCategoryDefinition>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();
    public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SlaSetting> SlaSettings => Set<SlaSetting>();
    public DbSet<PrivacyPolicy> PrivacyPolicies => Set<PrivacyPolicy>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.ClientDocumentNumber);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        modelBuilder.Entity<Ticket>(e =>
        {
            e.HasIndex(x => x.Number).IsUnique();
            e.HasOne(x => x.Requester).WithMany(x => x.RequestedTickets).HasForeignKey(x => x.RequesterId);
            e.HasOne(x => x.Assignee).WithMany(x => x.AssignedTickets).HasForeignKey(x => x.AssigneeId);
            e.HasOne(x => x.CategoryItem).WithMany().HasForeignKey(x => x.CategoryItemId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.CategoryItemId);
        });

        modelBuilder.Entity<TicketCategoryDefinition>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120);
            e.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ParentId, x.SortOrder });
        });

        modelBuilder.Entity<SlaSetting>(e => e.HasKey(x => x.Priority));
        modelBuilder.Entity<PrivacyPolicy>(e => e.HasKey(x => x.Id));
    }
}
