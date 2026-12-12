using Godot;

namespace TheForgottenQuest.Data;

/// <summary>
/// A magic staff: attacking casts its one spell instead of swinging. The spell is a projectile fired
/// towards the mouse cursor; it arcs down under ProjectileGravity and explodes on the first enemy or
/// wall it touches. The flight path is not shown unless ShowAimGuide is on.
/// </summary>
[GlobalClass]
public partial class StaffData : WeaponData
{
	[ExportGroup("Spell")]
	[Export] public string SpellName { get; set; } = "Fire Bolt";
	/// <summary>Looping strip of square frames for the flying projectile.</summary>
	[Export] public Texture2D ProjectileTexture { get; set; }
	[Export] public float ProjectileScale { get; set; } = 0.5f;
	/// <summary>Angle (degrees) the projectile art points to. 0 = right (orbs); -45 = up-right (arrows drawn like weapons).</summary>
	[Export] public float ProjectileTextureAngle { get; set; }
	[Export] public float ProjectileSpeed { get; set; } = 220f;
	/// <summary>Seconds before the projectile fizzles out on its own.</summary>
	[Export] public float ProjectileLifetime { get; set; } = 1.2f;
	/// <summary>Downward pull in px/s²: the bolt leaves the hand towards the cursor and slowly drops. 0 = straight.</summary>
	[Export] public float ProjectileGravity { get; set; } = 180f;
	/// <summary>Strip of square frames played where the projectile hits.</summary>
	[Export] public Texture2D ImpactTexture { get; set; }
	[Export] public float ImpactScale { get; set; } = 0.45f;
	[Export] public AudioStream CastSound { get; set; }
	[Export] public AudioStream ImpactSound { get; set; }
	/// <summary>Frame of the player's cast animation on which the projectile leaves the hand.</summary>
	[Export] public int ReleaseFrame { get; set; } = 3;
	[Export] public Color LightColor { get; set; } = new(1f, 0.6f, 0.25f);
	/// <summary>Tiny pixel embers thrown out by the impact (0 = none).</summary>
	[Export] public int SparkCount { get; set; } = 9;
	/// <summary>Draw the dotted predicted arc while held. Off by default: the player aims by feel.</summary>
	[Export] public bool ShowAimGuide { get; set; }
	/// <summary>Poisons the enemy hit for this many seconds (1 damage per second). 0 = no poison.</summary>
	[Export] public float PoisonSeconds { get; set; }
}
