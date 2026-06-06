namespace GestaoChamados.Domain.Features;

public sealed class FeatureSet
{
    public bool InAppNotifications { get; init; }
    public bool EmailNotifications { get; init; }
    public bool Attachments { get; init; }
    public bool SlaOverdue { get; init; }
    public bool SlaConfiguration { get; init; }
    public bool Reports { get; init; }
    public bool RoleDashboards { get; init; }
    public bool LgpdConsent { get; init; }
    public bool UserManagement { get; init; }
    public string ScenarioLabel { get; init; } = string.Empty;
}
