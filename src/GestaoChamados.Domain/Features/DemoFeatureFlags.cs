using GestaoChamados.Domain.Enums;

namespace GestaoChamados.Domain.Features;

public static class DemoFeatureFlags
{
    public static FeatureSet For(DemoScenario scenario) => scenario switch
    {
        DemoScenario.Essential => new FeatureSet
        {
            ScenarioLabel = "Essencial",
            InAppNotifications = false,
            EmailNotifications = false,
            Attachments = true,
            SlaOverdue = false,
            SlaConfiguration = false,
            Reports = false,
            RoleDashboards = false,
            LgpdConsent = false,
            UserManagement = false
        },
        DemoScenario.Recommended => new FeatureSet
        {
            ScenarioLabel = "Recomendado",
            InAppNotifications = true,
            EmailNotifications = false,
            Attachments = true,
            SlaOverdue = false,
            SlaConfiguration = false,
            Reports = true,
            RoleDashboards = true,
            LgpdConsent = false,
            UserManagement = false
        },
        DemoScenario.Complete => new FeatureSet
        {
            ScenarioLabel = "Completo",
            InAppNotifications = true,
            EmailNotifications = true,
            Attachments = true,
            SlaOverdue = true,
            SlaConfiguration = true,
            Reports = true,
            RoleDashboards = true,
            LgpdConsent = true,
            UserManagement = true
        },
        _ => For(DemoScenario.Complete)
    };

    public static DemoScenario Resolve(DemoScenario? scenario) =>
        scenario ?? DemoScenario.Complete;
}
