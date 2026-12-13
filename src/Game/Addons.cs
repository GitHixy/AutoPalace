using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;


namespace AutoPalace.Game;

/// <summary>Finding the game's windows and answering them.</summary>
public static unsafe class Addons
{
    public const string DeepDungeonMenu = "DeepDungeonMenu";
    public const string DeepDungeonSaveData = "DeepDungeonSaveData";
    public const string DeepDungeonResult = "DeepDungeonResult";
    public const string SelectYesno = "SelectYesno";
    public const string SelectString = "SelectString";
    public const string SelectIconString = "SelectIconString";
    public const string Talk = "Talk";
    public const string ContentsFinderConfirm = "ContentsFinderConfirm";

    public static AtkUnitBase* Get(string name)
    {
        var mgr = RaptureAtkUnitManager.Instance();
        return mgr == null ? null : mgr->GetAddonByName(name);
    }

    /// <summary>The window exists, is shown and has finished loading.</summary>
    public static bool IsReady(AtkUnitBase* addon)
        => addon != null && addon->IsVisible && addon->UldManager.LoadedState == AtkLoadState.Loaded;

    public static bool IsReady(string name) => IsReady(Get(name));

    public static bool TryGetReady(string name, out AtkUnitBase* addon)
    {
        addon = Get(name);
        return IsReady(addon);
    }

    /// <summary>Sends integer values back to a window, like clicking one of its buttons.</summary>
    public static void Callback(AtkUnitBase* addon, bool close, params int[] values)
    {
        if (addon == null) return;
        var atk = stackalloc AtkValue[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            atk[i].Type = AtkValueType.Int;
            atk[i].Int = values[i];
        }
        Plugin.Log.Debug("Callback {Addon} [{Values}]", addon->NameString, string.Join(", ", values));
        addon->FireCallback((uint)values.Length, atk, close);
    }

    /// <summary>Every string the window carries, e.g. a prompt or the options of a menu.</summary>
    public static List<string> Strings(AtkUnitBase* addon)
    {
        var result = new List<string>();
        if (addon == null || addon->AtkValues == null) return result;
        for (var i = 0; i < addon->AtkValuesCount; i++)
        {
            var v = addon->AtkValues[i];
            if (v.Type is AtkValueType.String or AtkValueType.ManagedString or AtkValueType.ConstString)
            {
                try
                {
                    var text = v.GetValueAsString();
                    if (!string.IsNullOrWhiteSpace(text))
                        result.Add(text);
                }
                catch
                {
                    // A string we can't decode is just skipped.
                }
            }
        }
        return result;
    }

    /// <summary>The question a Yes/No box is asking.</summary>
    public static string YesnoText(AtkUnitBase* addon)
    {
        var strings = Strings(addon);
        return strings.Count > 0 ? strings[0] : string.Empty;
    }

    public static void ClickYes(AtkUnitBase* addon) => Callback(addon, true, 0);
    public static void ClickNo(AtkUnitBase* addon) => Callback(addon, true, 1);

    /// <summary>Picks an option of a SelectString menu.</summary>
    public static void SelectOption(AtkUnitBase* addon, int index) => Callback(addon, true, index);

    /// <summary>Clicks through one page of an NPC's dialogue.</summary>
    public static void AdvanceTalk(AtkUnitBase* addon)
    {
        if (addon == null) return;
        if (!IsReady(addon)) return;
        var stage = AtkStage.Instance();
        if (stage == null) return;

        // The game reads the event's listener and target: an empty event crashes it.
        var evt = new AtkEvent
        {
            Listener = &addon->AtkEventListener,
            Target = &stage->AtkEventTarget,
        };
        var data = new AtkEventData();
        addon->ReceiveEvent(AtkEventType.MouseClick, 0, &evt, &data);
    }

    /// <summary>Closes a window as if Escape was pressed.</summary>
    public static void Close(AtkUnitBase* addon)
    {
        if (addon != null)
            addon->Close(true);
    }

    /// <summary>The options of a SelectString or SelectIconString menu, in click order.</summary>
    public static List<string> MenuEntries(AtkUnitBase* addon, bool iconMenu)
    {
        var result = new List<string>();
        if (addon == null) return result;
        PopupMenu* menu = iconMenu
            ? &((AddonSelectIconString*)addon)->PopupMenu.PopupMenu
            : &((AddonSelectString*)addon)->PopupMenu.PopupMenu;
        for (var i = 0; i < menu->EntryCount; i++)
        {
            var ptr = menu->EntryNames[i].Value;
            result.Add(ptr == null ? string.Empty : Dalamud.Memory.MemoryHelper.ReadSeStringNullTerminated((nint)ptr).TextValue);
        }
        return result;
    }

    /// <summary>Index of the first option whose text contains <paramref name="needle"/>, or -1.</summary>
    public static int FindOption(List<string> options, Func<string, bool> match)
    {
        for (var i = 0; i < options.Count; i++)
            if (match(options[i]))
                return i;
        return -1;
    }
}
