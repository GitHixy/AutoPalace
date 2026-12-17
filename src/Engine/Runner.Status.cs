using System;
using System.Collections.Generic;
using System.Linq;
using AutoPalace.Game;

namespace AutoPalace.Engine;

/// <summary>Who is in charge right now, for the overlay's badges: VBM, AutoPalace, vnavmesh.</summary>
public sealed partial class Runner
{
    private bool vbmAiOn;
    private DateTime vbmAiCheckedAt = DateTime.MinValue;

    /// <summary>Why AutoPalace has taken VBM off (recovery, gaze, cairn, combat-walk...), empty when VBM drives.</summary>
    public IReadOnlyCollection<string> HaltReasons => halts;

    /// <summary>VBM's AI is switched on (asked at most twice a second: the overlay draws every frame).</summary>
    public bool VbmAiOn
    {
        get
        {
            if (DateTime.UtcNow - vbmAiCheckedAt > TimeSpan.FromSeconds(0.5))
            {
                vbmAiCheckedAt = DateTime.UtcNow;
                vbmAiOn = Vbm.AiEnabled;
            }
            return vbmAiOn;
        }
    }

    /// <summary>VBM fights but may not move, because AutoPalace is placing the character: what for, or null.</summary>
    public string? MovementHold =>
        dodgeHeld ? "dodging"
        : hornetHeld ? "Final Sting"
        : lookingAway ? "gaze"
        : dragHeld ? "pulling away"
        : chaseHeld ? "on the add"
        : null;

    public bool RaisingReady => raisingArmed;

    /// <summary>The monster AutoPalace holds VBM on with two or more around (Focus preset), or null.</summary>
    public string? HeldTarget => focusPreset && Plugin.TargetManager.Target is { } t ? t.Name.TextValue : null;

    /// <summary>Times stuck on this floor so far.</summary>
    public int StuckThisFloor => stuckCount;

    /// <summary>This title attempt's floors: how many, their average time, how often we got stuck.</summary>
    public (int Floors, double AvgSeconds, int Stuck, double Slowest, int SlowestFloor) RunPace()
    {
        var t = Config.TitleRun;
        if (!t.Active) return default;
        var floors = Telemetry.Recent.Where(r => r.Kind == "title" && r.Time >= t.StartedAt && r.Floor % 10 != 0).ToList();
        if (floors.Count == 0) return default;
        var slow = floors.MaxBy(r => r.Seconds)!;
        return (floors.Count, floors.Average(r => r.Seconds), floors.Sum(r => r.StuckEvents), slow.Seconds, slow.Floor);
    }

    public bool Transformed => GameActions.HasStatus(Ids.Transfigured);
}
