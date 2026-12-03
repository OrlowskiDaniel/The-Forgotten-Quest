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

    public Texture2D InHandTexture => HeldTexture ?? Icon;
}
