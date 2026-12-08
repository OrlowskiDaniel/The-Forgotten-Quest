using Godot;

namespace TheForgottenQuest.Data;

/// <summary>
/// An item that is used up with the Use key (right mouse): food and potions.
/// Create one .tres per item in resources/items/.
/// </summary>
[GlobalClass]
public partial class ConsumableData : ItemData
{
    /// <summary>Health restored when eaten. 0 = no healing.</summary>
    [Export] public int HealAmount { get; set; } = 2;
    /// <summary>Removes poison (antidote). Can be used at full health while poisoned.</summary>
    [Export] public bool CuresPoison { get; set; }
    [Export] public AudioStream UseSound { get; set; }
    /// <summary>Tint of the sparkle shown on the player when used.</summary>
    [Export] public Color EffectColor { get; set; } = new(0.55f, 1f, 0.55f);
}
