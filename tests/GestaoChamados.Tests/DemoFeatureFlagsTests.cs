using GestaoChamados.Application.Dtos;
using GestaoChamados.Domain.Enums;
using GestaoChamados.Domain.Features;

namespace GestaoChamados.Tests;

public class DemoFeatureFlagsTests
{
    [Theory]
    [InlineData(DemoScenario.Essential, false, true, false, false)]
    [InlineData(DemoScenario.Recommended, true, true, true, false)]
    [InlineData(DemoScenario.Complete, true, true, true, true)]
    public void Maps_scenario_to_core_flags(
        DemoScenario scenario,
        bool notifications,
        bool attachments,
        bool reports,
        bool userMgmt)
    {
        var flags = DemoFeatureFlags.For(scenario);
        Assert.Equal(notifications, flags.InAppNotifications);
        Assert.Equal(attachments, flags.Attachments);
        Assert.Equal(reports, flags.Reports);
        Assert.Equal(userMgmt, flags.UserManagement);
    }

    [Fact]
    public void Essential_blocks_sla_and_lgpd()
    {
        var flags = DemoFeatureFlags.For(DemoScenario.Essential);
        Assert.False(flags.SlaOverdue);
        Assert.False(flags.SlaConfiguration);
        Assert.False(flags.LgpdConsent);
        Assert.False(flags.RoleDashboards);
        Assert.Equal("Essencial", flags.ScenarioLabel);
    }

    [Fact]
    public void Complete_enables_all_features()
    {
        var flags = DemoFeatureFlags.For(DemoScenario.Complete);
        Assert.True(flags.InAppNotifications);
        Assert.True(flags.EmailNotifications);
        Assert.True(flags.Attachments);
        Assert.True(flags.SlaOverdue);
        Assert.True(flags.SlaConfiguration);
        Assert.True(flags.Reports);
        Assert.True(flags.RoleDashboards);
        Assert.True(flags.LgpdConsent);
        Assert.True(flags.UserManagement);
        Assert.Equal("Completo", flags.ScenarioLabel);
    }

    [Fact]
    public void Recommended_enables_notifications_and_reports_only()
    {
        var flags = DemoFeatureFlags.For(DemoScenario.Recommended);
        Assert.True(flags.InAppNotifications);
        Assert.True(flags.Reports);
        Assert.True(flags.RoleDashboards);
        Assert.False(flags.EmailNotifications);
        Assert.True(flags.Attachments);
        Assert.False(flags.UserManagement);
        Assert.Equal("Recomendado", flags.ScenarioLabel);
    }

    [Fact]
    public void For_unknown_scenario_defaults_to_complete()
    {
        var flags = DemoFeatureFlags.For((DemoScenario)999);
        Assert.True(flags.UserManagement);
        Assert.Equal("Completo", flags.ScenarioLabel);
    }

    [Fact]
    public void Resolve_defaults_to_complete_when_null()
    {
        Assert.Equal(DemoScenario.Complete, DemoFeatureFlags.Resolve(null));
        Assert.Equal(DemoScenario.Recommended, DemoFeatureFlags.Resolve(DemoScenario.Recommended));
    }
}
