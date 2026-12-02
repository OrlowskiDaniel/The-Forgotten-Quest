using Godot;

namespace TheForgottenQuest.Data;

public enum WeaponQuirk
{
    None,
    HitsAllInArc,
    Lifesteal,
    Projectile,
    Stun,
}

/// <summary>Stats for one weapon. Create one .tres per weapon in resources/weapons/.</summary>
[GlobalClass]
public partial class WeaponData : Resource
{
    [Export] public string DisplayName { get; set; } = "";
    [Export] public Texture2D Icon { get; set; }
    [Export] public int Damage { get; set; } = 1;
    [Export] public float Cooldown { get; set; } = 0.35f;
    [Export] public float Range { get; set; } = 16f;
    [Export] public float Knockback { get; set; } = 100f;
    [Export] public WeaponQuirk Quirk { get; set; } = WeaponQuirk.None;
}
