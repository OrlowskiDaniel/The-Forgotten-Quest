using Godot;

namespace TheForgottenQuest.Data;

/// <summary>Equipment slots. Drawn on the player in this order, bottom to top.</summary>
public enum ArmorSlot
{
    Feet,
    Legs,
    Body,
    Hands,
    Shoulders,
    Head,
}

/// <summary>
/// A piece of armour. Frames is a SpriteFrames with the SAME animation names and frame counts as the
/// player (resources/sprite_frames/player_frames.tres); it is drawn on top of the player and kept on
/// the same frame, so the armour moves with him. Leave Frames empty for stat-only armour (rings, amulets).
/// </summary>
[GlobalClass]
public partial class ArmorData : ItemData
{
    [Export] public ArmorSlot Slot { get; set; } = ArmorSlot.Body;
    /// <summary>Damage taken is reduced by the total defense of all worn pieces (a hit always does at least 1).</summary>
    [Export] public int Defense { get; set; } = 1;
    [Export] public SpriteFrames Frames { get; set; }
}
