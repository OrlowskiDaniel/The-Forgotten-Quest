using Godot;

namespace TheForgottenQuest.Data;

/// <summary>
/// An item that is put down in the world with the Use key (right mouse), e.g. a chest.
/// ScenePath is what gets placed; its root should be a Node2D with the origin at its feet.
/// (A path, not a PackedScene: the placed scene points back at this item, and two resources that
/// load each other would be a circular reference.)
/// </summary>
[GlobalClass]
public partial class PlaceableData : ItemData
{
    [Export(PropertyHint.File, "*.tscn")] public string ScenePath { get; set; } = "";
    /// <summary>How far in front of the player (pixels) the object is placed.</summary>
    [Export] public float PlaceDistance { get; set; } = 26f;
    /// <summary>Width the object needs; placing fails when another placed object is closer than this.</summary>
    [Export] public float Footprint { get; set; } = 20f;
    [Export] public AudioStream PlaceSound { get; set; }
}
