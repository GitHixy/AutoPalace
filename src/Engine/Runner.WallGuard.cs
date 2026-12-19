using System;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.SubKinds;

namespace AutoPalace.Engine;

/// <summary>
/// Running into a wall, caught in a second and a half, not five: the game's collision says a wall is right in front
/// (under a yard) and the character hasn't moved. Sixteen rays find where the room is, and vnavmesh walks a few yards
/// that way (towards the Cairn when it's open, otherwise away from the wall), never across a possible trap. Users saw the
/// character walking into walls for minutes with our own walks (combat-walk, vnavmesh) running.
/// </summary>
public sealed partial class Runner
{
    private Vector3 wallPos;
    private DateTime wallSince = DateTime.MinValue;
    private DateTime lastWallEscape = DateTime.MinValue;
    private int wallEscapes;
    private Vector3 wallEscapeFrom;
    private int wallProbeFloor = -1;

    private DateTime wallReadAt = DateTime.MinValue;
    private float wallRead = -1f;
    private int wallEscapesFloor = -1;

    /// <summary>Wall escapes on this floor (the overlay's AntiStuck badge).</summary>
    public int WallEscapesThisFloor { get; private set; }

    /// <summary>When the last step away from a wall started.</summary>
    public DateTime LastWallEscape => lastWallEscape;

    /// <summary>
    /// For the overlay: the nearest wall around the character (16 rays, up to 10 y), read again every quarter second.
    /// Negative outside the Palace.
    /// </summary>
    public float NearestWall
    {
        get
        {
            var now = DateTime.UtcNow;
            if (now - wallReadAt < TimeSpan.FromSeconds(0.25)) return wallRead;
            wallReadAt = now;
            var player = GameActions.Player;
            wallRead = player == null || !Snap.InPalace ? -1f : Walls.Around(player.Position, null, 10f).Min(r => r.Room);
            return wallRead;
        }
    }

    /// <summary>True when it started a step away from a wall.</summary>
    private bool WallGuard(DateTime now, IPlayerCharacter player)
    {
        var pos = player.Position;
        // Once a floor, the room around us in the log: proof the collision rays see the walls.
        if (wallProbeFloor != floor)
        {
            wallProbeFloor = floor;
            var rays = Walls.Around(pos, null, 30f);
            Plugin.Log.Info("Floor {Floor}: wall rays from the start, room {Min:F1}-{Max:F1} y over 16 directions",
                floor, rays.Min(r => r.Room), rays.Max(r => r.Room));
        }
        if (backingOff || lookingAway || holdingForRecovery || pinnedOnCairn || dodgeHeld || player.IsCasting
            || (GameActions.InCombat && !Navmesh.Busy))
        {
            wallSince = DateTime.MinValue;
            return false;
        }
        if (wallSince == DateTime.MinValue || Vector3.Distance(pos, wallPos) > 0.3f)
        {
            wallPos = pos;
            wallSince = now;
            return false;
        }
        if (now - wallSince < TimeSpan.FromSeconds(1.5) || now - lastWallEscape < TimeSpan.FromSeconds(3)) return false;

        // Opening a coffer or standing at the Cairn, the exit or the hoard: meant to stand there.
        if (Plugin.ObjectTable.Any(o => o.ObjectKind is ObjectKind.Treasure or ObjectKind.EventObj
                                        && Vector3.Distance(o.Position, pos) < 3f))
            return false;
        var facing = new Vector3(MathF.Sin(player.Rotation), 0, MathF.Cos(player.Rotation));
        var ahead = Walls.Clearance(pos, facing, 3f);
        if (ahead > 1f) return false;

        // The same wall again and again: a wider step each time.
        if (wallEscapesFloor != floor) { wallEscapesFloor = floor; WallEscapesThisFloor = 0; }
        wallEscapes = now - lastWallEscape < TimeSpan.FromSeconds(30) && Vector3.Distance(pos, wallEscapeFrom) < 8f ? wallEscapes + 1 : 0;
        lastWallEscape = now;
        wallEscapeFrom = pos;
        wallSince = now;

        var cairn = Snap.PassageActive ? GameActions.Nearest(Ids.CairnOfPassage, targetableOnly: false) : null;
        var prefer = cairn != null ? cairn.Position - pos : -facing;
        var reach = 5f + 2f * Math.Min(wallEscapes, 3);
        foreach (var (dir, room) in Walls.Around(pos, prefer, reach + 1f))
        {
            if (room < 2.5f || Vector3.Dot(dir, facing) > 0.7f) continue;
            var goal = pos + dir * Math.Min(reach, room - 0.8f);
            if (!StraightLineClear(pos, goal) || !Navmesh.OnMesh(goal)) continue;
            backingOff = true;
            backOffAt = now;
            backOffFrom = pos;
            Halt("back-off", true);
            // In a fight (our own walk running into the wall) the target stays: VBM picks the fight up again from there.
            if (!GameActions.InCombat) ClearTarget();
            if (Navmesh.Busy) Navmesh.Stop();
            Navmesh.MoveTo(goal);
            watchPos = pos;
            watchSince = now;
            WallEscapesThisFloor++;
            Plugin.Log.Info("Floor {Floor}: wall {Ahead:F1} y ahead and not moving, stepping {Step:F1} y to the open side ({Room:F0} y of room, try {Try})",
                floor, ahead, Vector3.Distance(pos, goal), room, wallEscapes + 1);
            return true;
        }
        Plugin.Log.Debug("Floor {Floor}: wall {Ahead:F1} y ahead, no open side without a possible trap", floor, ahead);
        return false;
    }
}
