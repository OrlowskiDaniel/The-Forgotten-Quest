using Godot;

namespace TheForgottenQuest.Data;

public enum ToolKind
{
    Pickaxe,
    Axe,
    Shovel,
    Hammer,
}

/// <summary>
/// A tool is a weapon (it can hit enemies) that also works on the world: mining blocks, chopping trees.
/// Power decides which blocks it can break (see doc "13 - Player, Inventory & Equipment").
/// </summary>
[GlobalClass]
public partial class ToolData : WeaponData
{
    [ExportGroup("Tool")]
    [Export] public ToolKind Kind { get; set; } = ToolKind.Pickaxe;
    [Export] public int Power { get; set; } = 1;
    /// <summary>Seconds per hit on a block.</summary>
    [Export] public float UseSpeed { get; set; } = 0.4f;
}
