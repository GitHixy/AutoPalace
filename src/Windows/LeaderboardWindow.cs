using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using AutoPalace.UI;

namespace AutoPalace.Windows;

/// <summary>
/// Each job's three best title runs, one per installation, from the site's data (shown only here, not on the site):
/// the overlay's Leaderboards button. Installations show as a short hash of their id; ours is marked "You".
/// </summary>
public class LeaderboardWindow : Window
{
    private const string Endpoint = Plugin.WebsiteUrl + "/api/autopalace/leaderboard";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    /// <summary>Every job the Palace lets in, by role (the site's order).</summary>
    private static readonly (string Role, string[] Jobs)[] PalaceJobs =
    [
        ("Tank", ["PLD", "WAR", "DRK", "GNB"]),
        ("Healer", ["WHM", "SCH", "AST", "SGE"]),
        ("Melee", ["MNK", "DRG", "NIN", "SAM", "RPR", "VPR"]),
        ("Ranged", ["BRD", "MCH", "DNC"]),
        ("Caster", ["BLM", "SMN", "RDM", "PCT"]),
    ];

    private static readonly Vector4[] Medals =
    [
        new(0.91f, 0.78f, 0.42f, 1f), // gold
        new(0.79f, 0.82f, 0.86f, 1f), // silver
        new(0.79f, 0.54f, 0.35f, 1f), // bronze
    ];

    private sealed record Leader(string Job, int Rank, string Tag, int Floor, bool Died, bool TimedOut, DateTime Date, string Version);

    private readonly Plugin plugin;
    private Dictionary<string, List<Leader>>? byJob;
    private string? error;
    private bool loading;
    private DateTime loadedAt = DateTime.MinValue;
    private string? ownTag;

    public LeaderboardWindow(Plugin plugin) : base("Leaderboards###AutoPalaceLeaderboards")
    {
        this.plugin = plugin;
        IsOpen = false;
        Size = new Vector2(760, 520);
        SizeConstraintMin = new Vector2(560, 360);
        SizeConstraintMax = new Vector2(1200, 1000);
        CenterOnAppearing = true;
    }

    /// <summary>Opens it, fetching again when the last copy is over two minutes old.</summary>
    public void Show()
    {
        IsOpen = true;
        if (DateTime.UtcNow - loadedAt > TimeSpan.FromMinutes(2)) Load();
    }

    private void Load()
    {
        if (loading) return;
        loading = true;
        error = null;
        Task.Run(async () =>
        {
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, Endpoint);
                req.Headers.UserAgent.ParseAdd("AutoPalace");
                using var res = await Http.SendAsync(req);
                if (!res.IsSuccessStatusCode) { error = $"The site answered {(int)res.StatusCode}."; return; }
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                var list = new List<Leader>();
                foreach (var e in doc.RootElement.GetProperty("leaders").EnumerateArray())
                    list.Add(new Leader(
                        e.GetProperty("job").GetString() ?? "?",
                        e.GetProperty("rank").GetInt32(),
                        e.GetProperty("tag").GetString() ?? "",
                        e.GetProperty("floor").GetInt32(),
                        e.GetProperty("died").GetBoolean(),
                        e.GetProperty("timedOut").GetBoolean(),
                        e.TryGetProperty("date", out var d) && d.TryGetDateTime(out var dt) ? dt : DateTime.MinValue,
                        e.GetProperty("version").GetString() ?? ""));
                byJob = list.GroupBy(l => l.Job).ToDictionary(g => g.Key, g => g.OrderBy(l => l.Rank).ToList());
                loadedAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                error = "Couldn't reach the site.";
                Plugin.Log.Debug("Leaderboards: {Error}", ex.Message);
            }
            finally
            {
                loading = false;
            }
        });
    }

    /// <summary>The short hash the site shows for this installation (sha256 of its id, first 6 hex digits).</summary>
    private string OwnTag()
    {
        if (ownTag != null) return ownTag;
        var id = plugin.Configuration.InstallId;
        if (string.IsNullOrEmpty(id)) return string.Empty;
        ownTag = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id.ToLowerInvariant())))[..6].ToLowerInvariant();
        return ownTag;
    }

    private static string RunEnd(Leader l)
        => l.Floor >= 200 && !l.Died && !l.TimedOut ? "Necromancer: floor 200 cleared"
            : l.Died ? $"KO on floor {l.Floor}"
            : l.TimedOut ? $"time ran out on floor {l.Floor}"
            : $"reached floor {l.Floor}";

    protected override void DrawContents()
    {
        BgAlpha = 0.94f;
        Theme.WindowHeader(FontAwesomeIcon.Trophy, "Leaderboards", "Best 3 title runs per job · one per player · anonymous",
            () =>
            {
                if (Theme.IconButton("##lbRefresh", FontAwesomeIcon.SyncAlt, loading ? "Loading..." : "Refresh")) Load();
            });

        if (byJob == null)
        {
            if (loading) { ImGui.Dummy(new Vector2(0, 40)); Theme.Spinner(); }
            else Theme.EmptyState(FontAwesomeIcon.Wifi, error ?? "No data yet", "The leaderboards come from the site.");
            return;
        }
        if (error != null) Theme.Badge(error, Theme.Warn);

        var me = OwnTag();
        var avail = ImGui.GetContentRegionAvail().X;
        var cols = avail > 700 ? 5 : avail > 520 ? 3 : 2;
        var gap = 10f;
        var colW = (avail - gap * (cols - 1)) / cols;

        using var body = Theme.Region("##lbBody", new Vector2(0, ImGui.GetContentRegionAvail().Y));
        if (!body) return;
        if (ImGui.BeginTable("##lbRoles", cols, ImGuiTableFlags.None))
        {
            for (var i = 0; i < cols; i++) ImGui.TableSetupColumn($"c{i}", ImGuiTableColumnFlags.WidthFixed, colW);
            foreach (var (role, jobs) in PalaceJobs)
            {
                ImGui.TableNextColumn();
                using (new Theme.FontScale(0.8f))
                    ImGui.TextColored(Theme.TextMuted, role.ToUpperInvariant());
                foreach (var job in jobs)
                    JobCard(job, byJob.TryGetValue(job, out var top) ? top : [], me, colW - 4f);
            }
            ImGui.EndTable();
        }
        if (loadedAt != DateTime.MinValue)
            using (new Theme.FontScale(0.8f))
                ImGui.TextColored(Theme.TextMuted, $"Updated {(DateTime.UtcNow - loadedAt).TotalMinutes:0} min ago · from the community reports.");
    }

    private static void JobCard(string job, List<Leader> top, string me, float width)
    {
        var dl = ImGui.GetWindowDrawList();
        var line = ImGui.GetTextLineHeight();
        var rows = Math.Max(1, top.Count);
        var h = line * (1.15f + rows * 0.95f) + 10f;
        var p = ImGui.GetCursorScreenPos();
        var mine = top.Any(l => l.Tag == me);
        var accent = top.Count == 0 ? Theme.TextMuted : mine ? Theme.Good : Medals[0];
        dl.AddRectFilled(p, p + new Vector2(width, h), Theme.U32(accent, top.Count == 0 ? 0.03f : 0.07f), 4f);
        dl.AddRect(p, p + new Vector2(width, h), Theme.U32(accent, top.Count == 0 ? 0.15f : 0.3f), 4f);
        dl.AddText(p + new Vector2(7, 4), Theme.U32(top.Count == 0 ? Theme.TextMuted : Theme.Text), job);

        var y = p.Y + 4 + line * 1.1f;
        if (top.Count == 0)
        {
            using (new Theme.FontScale(0.82f))
                dl.AddText(new Vector2(p.X + 7, y), Theme.U32(Theme.TextMuted, 0.7f), "No data");
        }
        foreach (var l in top)
        {
            using (new Theme.FontScale(0.82f))
            {
                var rowY = y;
                var medal = Medals[Math.Clamp(l.Rank - 1, 0, 2)];
                dl.AddText(new Vector2(p.X + 7, rowY), Theme.U32(medal), $"#{l.Rank}");
                var you = l.Tag == me;
                dl.AddText(new Vector2(p.X + 30, rowY), Theme.U32(you ? Theme.Good : Theme.TextMuted), you ? "You" : l.Tag);
                var mark = l.Died ? "KO" : l.TimedOut ? "time" : l.Floor >= 200 ? "NEC" : "up";
                var right = $"{l.Floor}  {mark}";
                var rw = ImGui.CalcTextSize(right).X;
                dl.AddText(new Vector2(p.X + width - rw - 7, rowY),
                    Theme.U32(l.Died ? Theme.TextMuted : l.TimedOut ? Theme.Warn : Theme.Good), right);
                // Hover: how it ended, when, on which version.
                var rowMin = new Vector2(p.X, rowY);
                var rowMax = new Vector2(p.X + width, rowY + line * 0.95f);
                if (ImGui.IsMouseHoveringRect(rowMin, rowMax))
                    ImGui.SetTooltip($"#{l.Rank} · {(you ? "you" : $"player {l.Tag}")} · {RunEnd(l)}"
                                     + (l.Date != DateTime.MinValue ? $" · {l.Date.ToLocalTime():d MMM}" : "") + $" · v{l.Version}");
            }
            y += line * 0.95f;
        }
        ImGui.Dummy(new Vector2(width, h + 5f));
    }
}
