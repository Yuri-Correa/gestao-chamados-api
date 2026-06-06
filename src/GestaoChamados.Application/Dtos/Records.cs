using GestaoChamados.Domain.Enums;
using GestaoChamados.Domain.Features;

namespace GestaoChamados.Application.Dtos;

public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, UserMeResponse User);

public record UserMeResponse(
    Guid Id,
    string Name,
    string Email,
    UserRole Role,
    DemoScenario DemoScenario,
    FeatureSet Features,
    bool ConsentGiven);

public record TicketListItemDto(
    Guid Id,
    int Number,
    string Title,
    TicketCategory Category,
    Guid? CategoryItemId,
    string CategoryName,
    string? SubCategoryName,
    TicketPriority Priority,
    TicketStatus Status,
    string RequesterName,
    string? AssigneeName,
    DateTime OpenedAt,
    bool IsOverdue);

public record TicketDetailDto(
    Guid Id,
    int Number,
    string Title,
    string Description,
    TicketCategory Category,
    Guid? CategoryItemId,
    string CategoryName,
    string? SubCategoryName,
    TicketPriority Priority,
    TicketStatus Status,
    Guid RequesterId,
    string RequesterName,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    bool IsOverdue,
    IReadOnlyList<CommentDto> Comments,
    IReadOnlyList<HistoryDto> History,
    IReadOnlyList<AttachmentDto> Attachments);

public record CommentDto(Guid Id, string AuthorName, string Content, DateTime CreatedAt);
public record HistoryDto(string Action, string? OldValue, string? NewValue, string UserName, DateTime CreatedAt);
public record AttachmentDto(Guid Id, string FileName, long SizeBytes, DateTime CreatedAt);

public record CreateTicketRequest(string Title, string Description, Guid CategoryItemId, TicketPriority? Priority);
public record PublicCreateTicketRequest(
    string Title,
    string Description,
    Guid CategoryItemId,
    TicketPriority? Priority,
    string ContactName,
    string ContactEmail,
    string? ContactPhone);
public record PublicTicketCreatedResponse(int Number, Guid Id, string Message);
public record UpdateTicketRequest(string Title, string Description, Guid CategoryItemId, TicketPriority Priority, TicketStatus Status, Guid? AssigneeId);
public record CreateCommentRequest(string Content);

public record TicketCategoryTreeItemDto(
    Guid Id,
    string Name,
    TicketPriority DefaultPriority,
    int SortOrder,
    IReadOnlyList<TicketCategoryTreeItemDto> Children);

public record TicketCategoryAdminItemDto(
    Guid Id,
    string Name,
    TicketPriority DefaultPriority,
    Guid? ParentId,
    string? ParentName,
    int SortOrder,
    bool IsActive);

public record CreateTicketCategoryRequest(
    string Name,
    TicketPriority DefaultPriority,
    Guid? ParentId,
    int SortOrder);

public record UpdateTicketCategoryRequest(
    string Name,
    TicketPriority DefaultPriority,
    Guid? ParentId,
    int SortOrder,
    bool IsActive);

public record DashboardDto(
    int Total,
    int Open,
    int InAnalysis,
    int InProgress,
    int Closed,
    int ResolvedThisMonth,
    int Overdue,
    int WaitingClient,
    Dictionary<string, int> ByCategory,
    Dictionary<string, int> ByPriority,
    Dictionary<string, int> ByStatus);

public record NotificationDto(Guid Id, string Title, string Message, bool IsRead, DateTime CreatedAt, Guid? TicketId);
public record SlaSettingDto(TicketPriority Priority, int Hours);
public record SlaSettingUpsertDto(TicketPriority Priority, int? Hours, int? ResponseHours, int? ResolutionHours);
public record PrivacyPolicyDto(string Content, DateTime UpdatedAt);
public record ConsentRequest(bool Accepted);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Token, string NewPassword);

public record CreateUserRequest(string Name, string Email, string Password, UserRole Role, DemoScenario DemoScenario);
public record UpdateUserRequest(string Name, string Email, UserRole Role, DemoScenario DemoScenario, bool Reactivate, string CurrentPassword);
public record DeleteUserRequest(string CurrentPassword);
public record AssigneeOptionDto(Guid Id, string Name);

public record ClientReportTicketDto(
    Guid Id,
    int Number,
    string Title,
    TicketStatus Status,
    TicketPriority Priority,
    DateTime OpenedAt,
    string? AssigneeName,
    string? ClientOrganizationName = null,
    string? ClientDocumentNumber = null);

public record ClientReportGroupDto(
    string DocumentType,
    string DocumentNumber,
    string OrganizationName,
    int OpenCount,
    int InProgressCount,
    int ResolvedCount,
    int TotalCount,
    IReadOnlyList<ClientReportTicketDto> Tickets);

public record AnalystReportRowDto(
    Guid AnalystId,
    string AnalystName,
    int OpenCount,
    int InProgressCount,
    int ResolvedCount,
    int TotalCount,
    IReadOnlyList<ClientReportTicketDto> Tickets);

public record ReportsOverviewDto(
    IReadOnlyList<ClientReportGroupDto> Clients,
    IReadOnlyList<AnalystReportRowDto> Analysts);
