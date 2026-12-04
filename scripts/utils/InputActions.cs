using Godot;

namespace TheForgottenQuest.Utils;

/// <summary>Input action names from Project Settings → Input Map. Use these instead of string literals.</summary>
public static class InputActions
{
    public static readonly StringName MoveLeft = "move_left";
    public static readonly StringName MoveRight = "move_right";
    public static readonly StringName Jump = "jump";
    public static readonly StringName Attack = "attack";
    public static readonly StringName Interact = "interact";
    public static readonly StringName Dash = "dash";
    public static readonly StringName Pause = "pause";
    /// <summary>Right mouse / K: use the held item (hold with a tool to keep working, eat food, place a chest).</summary>
    public static readonly StringName Use = "use";
    public static readonly StringName Inventory = "inventory";
    public static readonly StringName QuestLog = "quest_log";
    public static readonly StringName WeaponNext = "weapon_next";
    public static readonly StringName WeaponPrev = "weapon_prev";
    public static readonly StringName UiAccept = "ui_accept";

    /// <summary>weapon_1 … weapon_9 (index 0 = weapon_1).</summary>
    public static readonly StringName[] WeaponSlots =
    {
        "weapon_1", "weapon_2", "weapon_3", "weapon_4", "weapon_5",
        "weapon_6", "weapon_7", "weapon_8", "weapon_9",
    };
}
