using System.Linq;
using AutoPalace.Services;
using Xunit;

namespace AutoPalace.Tests;

public class DeathLogTests
{
    [Theory]
    [InlineData(10, false)]                              // still in the log: not twice
    [InlineData(DiagnosticsLog.Capacity + 10, true)]
    public void A_death_stays_for_the_report(int linesAfter, bool added)
    {
        var log = new DiagnosticsLog(() => null!);
        try { log.Info("killed by the Apa"); } catch { /* no Dalamud log here */ }
        log.KeepDeath();
        System.Threading.Thread.Sleep(20);
        for (var i = 0; i < linesAfter; i++)
            try { log.Debug("walking"); } catch { /* no Dalamud log here */ }
        var report = log.ForReport();
        Assert.Single(report, e => e.Message == "killed by the Apa");
        Assert.Equal(added, report.Any(e => e.Message.StartsWith("-----")));
    }
}
