using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AutoPalace.Game;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;

namespace AutoPalace.Engine;

/// <summary>
/// The bronze coffers monsters drop (more of them under Fortune) are always opened (user): pomanders and potions
/// for the wall and the bosses, and a dropped one is never a mimic. VBM opens them most of the time; when one sits
/// within reach and VBM walks on or idles, we walk over and open it ourselves. Not transformed (it can't be opened),
/// not in a fight, not with a pack asleep around it, one try per coffer.
/// </summary>
public sealed partial class Runner
{
    private const float DropReach = 30f;
    private readonly Dictionary<ulong, DateTime> dropSeen = [];
    private readonly HashSet<ulong> dropTried = [];
    private ulong dropGoing;
    private DateTime dropGoingSince = DateTime.MinValue;
    private DateTime dropInteractAt = DateTime.MinValue;
    private int dropFloor;

    /// <summary>True while walking to, or opening, a coffer VBM left behind.</summary>
    private bool OpenDroppedCoffers(DateTime now)
    {
        if (dropFloor != floor)
        {
            dropFloor = floor;
            dropSeen.Clear();
            dropTried.Clear();
            EndDrop();
        }
        var player = GameActions.Player;
        if (player == null || Snap.IsBossFloor || GameActions.InCombat || GameActions.IsDead
            || GameActions.HasStatus(Ids.Transfigured) || !GameActions.Ready)
        {
            EndDrop();
            return false;
        }

        var coffers = Plugin.ObjectTable
            .Where(o => o.IsTargetable && o.ObjectKind == ObjectKind.Treasure
                        && Vector3.Distance(o.Position, player.Position) < DropReach)
            .ToList();
        foreach (var c in coffers)
            dropSeen.TryAdd(c.GameObjectId, now);

        // The one we're on: open it when there, give up after 15 s.
        if (dropGoing != 0)
        {
            var target = coffers.FirstOrDefault(o => o.GameObjectId == dropGoing);
            if (target == null)
            {
                EndDrop();
                return false;
            }
            if (now - dropGoingSince > TimeSpan.FromSeconds(15))
            {
                Note($"Floor {floor}: couldn't get to the coffer, leaving it.");
                Navmesh.Stop();
                EndDrop();
                return false;
            }
            if (GameActions.FlatDistance(target.Position, player.Position) < 2.5f)
            {
                Navmesh.Stop();
                if (now - dropInteractAt > TimeSpan.FromSeconds(1.5) && !GameActions.Occupied)
                {
                    dropInteractAt = now;
                    GameActions.Interact(target);
                }
                return true;
            }
            if (!Navmesh.Busy && !SafeNavBusy) SafeMoveTo(target.Position, "a dropped coffer", now);
            return true;
        }

        // A coffer VBM has had 4 s to go for and didn't.
        var left = coffers
            .Where(o => !dropTried.Contains(o.GameObjectId) && now - dropSeen[o.GameObjectId] > TimeSpan.FromSeconds(4)
                        && SleepersAround(o.Position, GuardRadius).Count == 0)
            .OrderBy(o => Vector3.Distance(o.Position, player.Position))
            .FirstOrDefault();
        if (left == null) return false;
        // VBM already on its way there: let it.
        if (Vector3.Distance(left.Position, player.Position) < 2.5f || (Navmesh.Busy && !SafeNavBusy)) return false;

        dropTried.Add(left.GameObjectId);
        dropGoing = left.GameObjectId;
        dropGoingSince = now;
        Note($"Floor {floor}: a coffer {Vector3.Distance(left.Position, player.Position):F0} y away was left behind, opening it.");
        Halt("dropped coffer", true);
        return true;
    }

    private void EndDrop()
    {
        dropGoing = 0;
        Halt("dropped coffer", false);
    }
}
