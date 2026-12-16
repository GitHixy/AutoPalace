using System;
using System.Collections.Generic;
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

    public bool Transformed => GameActions.HasStatus(Ids.Transfigured);
}
