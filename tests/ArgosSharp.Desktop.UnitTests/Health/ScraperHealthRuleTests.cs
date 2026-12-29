using ArgosSharp.Desktop.Health;
using FluentAssertions;

namespace ArgosSharp.Desktop.UnitTests.Health;

public class ScraperHealthRuleTests
{
    private static HealthProbeResult OkProbe(int items = 5) => new(true, 200, true, items, items, null);

    [Test]
    public void Classify_WhenStructureOkAndSearchHasNoNews_ShouldBeSemNoticias()
    {
        var search = new HealthProbeResult(false, 200, false, 0, 0, "Seletor raiz não encontrou cards.");

        var (status, reason) = ScraperHealthRule.Classify(OkProbe(), search, null);

        status.Should().Be(ScraperHealthStatus.SemNoticias);
        reason.Should().Contain("não é erro");
    }

    [Test]
    public void Classify_WhenStructureHttpError_ShouldBeQuebrado()
    {
        var structure = new HealthProbeResult(false, 503, false, 0, 0, "Service Unavailable");

        var (status, reason) = ScraperHealthRule.Classify(structure, OkProbe(), null);

        status.Should().Be(ScraperHealthStatus.Quebrado);
        reason.Should().Contain("HTTP 503");
    }

    [Test]
    public void Classify_WhenStructureSelectorMissing_ShouldBeQuebradoWithLayoutReason()
    {
        var structure = new HealthProbeResult(false, 200, false, 0, 0, "Seletor raiz não encontrou cards.");

        var (status, reason) = ScraperHealthRule.Classify(structure, OkProbe(), null);

        status.Should().Be(ScraperHealthStatus.Quebrado);
        reason.Should().Contain("mudança de layout");
    }

    [Test]
    public void Classify_WhenItemsDropSharply_ShouldBeAtencao()
    {
        var previous = new ScraperHealthReport(
            "sjc", nameof(ScraperHealthStatus.Ok), "OK", DateTimeOffset.UtcNow.AddDays(-1),
            10, 10, null, null, null);

        var (status, reason) = ScraperHealthRule.Classify(OkProbe(1), OkProbe(1), previous);

        status.Should().Be(ScraperHealthStatus.Atencao);
        reason.Should().Contain("caiu de 10 para 1");
    }

    [Test]
    public void Classify_WhenSearchFailsWithHttpError_ShouldBeAtencao()
    {
        var search = new HealthProbeResult(false, 500, false, 0, 0, "Internal Server Error");

        var (status, _) = ScraperHealthRule.Classify(OkProbe(), search, null);

        status.Should().Be(ScraperHealthStatus.Atencao);
    }

    [Test]
    public void Classify_WhenEverythingHealthy_ShouldBeOk()
    {
        var (status, reason) = ScraperHealthRule.Classify(OkProbe(), OkProbe(2), null);

        status.Should().Be(ScraperHealthStatus.Ok);
        reason.Should().BeNull();
    }

    [Test]
    public void RenderHtml_ShouldUseLeftBorderColorPerStatus()
    {
        var now = DateTimeOffset.UtcNow;
        var dashboard = new ScraperHealthDashboard(now, now,
        [
            new("a", nameof(ScraperHealthStatus.Ok), "OK", now, 5, 5, null, null, null),
            new("b", nameof(ScraperHealthStatus.Atencao), "Atenção", now, 1, 10, "queda", null, null),
            new("c", nameof(ScraperHealthStatus.Quebrado), "Quebrado", now, 0, null, "layout", null, null),
            new("d", nameof(ScraperHealthStatus.SemNoticias), "Sem notícias", now, 0, null, "sem resultado", null, null)
        ]);

        var html = HealthDashboardHost.RenderHtml(dashboard, "http://localhost:5088");

        html.Should().Contain("border-left: 8px solid #9ca3af");
        html.Should().Contain("border:'#22c55e'");
        html.Should().Contain("border:'#f59e0b'");
        html.Should().Contain("border:'#ef4444'");
        html.Should().Contain("border:'#3b82f6'");
        html.Should().Contain("Saúde dos scrapers");
    }
}
