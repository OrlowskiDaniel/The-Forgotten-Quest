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

/// <summary>Elemental bonus on hit (merchant weapons). Applied to enemies by the Player on a landed hit.</summary>
public enum WeaponElement
{
	None,
	/// <summary>Sets the enemy on fire: ElementPower damage every burn tick for ElementDuration seconds.</summary>
	Fire,
	/// <summary>Chills the enemy: moves and attacks at ElementPower speed (0.4 = 40 %) for ElementDuration seconds.</summary>
	Frost,
	/// <summary>A bolt jumps to up to ChainCount nearby enemies (within ChainRange), ElementPower damage each.</summary>
	Lightning,
}

/// <summary>How the player swings the item. Picks the attack animation set.</summary>
public enum AttackStyle
{
	/// <summary>Swords, sticks: slash, back-slash, overhead finisher.</summary>
	Swing,
	/// <summary>Axes, hammers, pickaxes: one heavy overhead chop.</summary>
	Chop,
	/// <summary>Daggers, spears: quick forward thrust.</summary>
	Thrust,
}

/// <summary>
/// A held item that can attack. The Icon doubles as the in-hand sprite: draw it pointing diagonally
/// up-right with the handle in the bottom-left corner, and set GripPoint to the pixel the hand holds.
/// </summary>
[GlobalClass]
public partial class WeaponData : ItemData
{
	[ExportGroup("Combat")]
	[Export] public int Damage { get; set; } = 1;
	[Export] public float Cooldown { get; set; } = 0.35f;
	[Export] public float Range { get; set; } = 16f;
	[Export] public float Knockback { get; set; } = 100f;
	[Export] public WeaponQuirk Quirk { get; set; } = WeaponQuirk.None;
	[Export] public AttackStyle Style { get; set; } = AttackStyle.Swing;

	[ExportGroup("In hand")]
	/// <summary>Sprite drawn in the hand. Empty = use Icon.</summary>
	[Export] public Texture2D HeldTexture { get; set; }
	/// <summary>Pixel of the texture that sits in the player's fist (the handle). Bottom-left for diagonal art.</summary>
	[Export] public Vector2 GripPoint { get; set; } = new(6, 26);
	/// <summary>Angle (degrees) the blade points to in the texture. -45 = up-right, the house style.</summary>
	[Export] public float TextureAngle { get; set; } = -45f;
	[Export] public float HeldScale { get; set; } = 0.8f;

	[ExportGroup("Effects")]
	/// <summary>Played when the swing starts. Empty = the player's default for this Style.</summary>
	[Export] public AudioStream SwingSound { get; set; }
	/// <summary>Played when the swing hits something. Empty = the player's default for this Style.</summary>
	[Export] public AudioStream HitSound { get; set; }
	/// <summary>Colour of the arc the item's tip leaves while swinging. Alpha = strength; 0 = no trail.</summary>
	[Export] public Color TrailColor { get; set; } = new(1f, 1f, 1f, 0.75f);

	[ExportGroup("Element")]
	[Export] public WeaponElement Element { get; set; } = WeaponElement.None;
	/// <summary>Fire: damage per burn tick. Frost: speed while chilled (0..1). Lightning: damage per chained enemy.</summary>
	[Export] public float ElementPower { get; set; } = 1f;
	/// <summary>Seconds the burn / chill lasts (a new hit refreshes it).</summary>
	[Export] public float ElementDuration { get; set; } = 3f;
	/// <summary>Lightning: how many other enemies the bolt can jump to, and how far.</summary>
	[Export] public int ChainCount { get; set; } = 2;
	[Export] public float ChainRange { get; set; } = 90f;
	/// <summary>One-shot strip played where the hit lands (ignite burst, frost shatter, zap).</summary>
	[Export] public Texture2D ElementHitEffect { get; set; }
	/// <summary>Looping strip drawn on the enemy while the status lasts (flames, ice crystals). Feet-anchored.</summary>
	[Export] public Texture2D ElementStatusEffect { get; set; }
	/// <summary>Frames in ElementStatusEffect / ElementHitEffect (their frames aren't square).</summary>
	[Export] public int ElementStatusFrames { get; set; } = 12;
	[Export] public int ElementHitFrames { get; set; } = 12;
	/// <summary>Fire: crackle on every burn tick. Lightning: the zap of each chained bolt.</summary>
	[Export] public AudioStream ElementSound { get; set; }

	public Texture2D InHandTexture => HeldTexture ?? Icon;
}
