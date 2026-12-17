using Godot;

namespace TheForgottenQuest.Data;

/// <summary>Stats for one enemy type. Create one .tres per enemy in resources/enemies/.</summary>
[GlobalClass]
public partial class EnemyData : Resource
{
	/// <summary>Used by Kill quests (QuestData.TargetId), e.g. "slime".</summary>
	[Export] public StringName Id { get; set; } = "";
	[Export] public string DisplayName { get; set; } = "";
	[Export] public int MaxHealth { get; set; } = 3;
	[Export] public int ContactDamage { get; set; } = 1;
	[Export] public int AttackDamage { get; set; } = 1;
	[Export] public float MoveSpeed { get; set; } = 40f;
	/// <summary>Speed while patrolling, as a fraction of MoveSpeed.</summary>
	[Export] public float PatrolSpeedFactor { get; set; } = 0.5f;
	[Export] public float DetectRange { get; set; } = 96f;
	/// <summary>Starts an attack when the player is this close (horizontally).</summary>
	[Export] public float AttackRange { get; set; } = 28f;
	[Export] public float AttackCooldown { get; set; } = 1.4f;
	/// <summary>Frames of the "attack" animation during which the attack hitbox is on.</summary>
	[Export] public Vector2I AttackHitFrames { get; set; } = new(3, 4);
	/// <summary>Knockback taken is multiplied by this (heavy enemies barely move).</summary>
	[Export] public float KnockbackTaken { get; set; } = 1f;
	[Export] public int XpReward { get; set; } = 5;
	/// <summary>
	/// Highest step or ledge (pixels) it can jump up onto, so it doesn't get stuck in dips and pits
	/// while chasing or patrolling. 0 = never jumps.
	/// </summary>
	[Export] public float JumpHeight { get; set; } = 40f;

	[ExportGroup("Night")]
	/// <summary>At night the enemy is tougher: health × this, speed × NightSpeedMultiplier, + NightDamageBonus.</summary>
	[Export] public float NightHealthMultiplier { get; set; } = 1f;
	[Export] public float NightSpeedMultiplier { get; set; } = 1f;
	[Export] public int NightDamageBonus { get; set; }

	[ExportGroup("Special attacks")]
	/// <summary>Jumps at the player when the attack starts (spiders). Speed (x towards the player, y up).</summary>
	[Export] public Vector2 LeapVelocity { get; set; } = Vector2.Zero;
	/// <summary>Seconds of poison the attack and contact hits put on the player. 0 = none.</summary>
	[Export] public float PoisonSeconds { get; set; }
	/// <summary>Ranged enemies (archers): this projectile is shot at the player on AttackHitFrames.X.</summary>
	[Export] public Texture2D ProjectileTexture { get; set; }
	/// <summary>Angle (degrees) the projectile art points to (-45 = up-right like the item icons).</summary>
	[Export] public float ProjectileTextureAngle { get; set; } = -45f;
	[Export] public float ProjectileSpeed { get; set; } = 200f;
	[Export] public float ProjectileGravity { get; set; } = 60f;
	/// <summary>Ranged enemies back off when the player comes closer than this.</summary>
	[Export] public float KeepDistance { get; set; }

	[ExportGroup("Drops")]
	/// <summary>Optional item dropped on death.</summary>
	[Export] public ItemData Drop { get; set; }
	[Export(PropertyHint.Range, "0,1")] public float DropChance { get; set; } = 0.5f;
	[Export] public Vector2I DropAmount { get; set; } = new(1, 1);
	/// <summary>Optional second drop (coins), with its own chance.</summary>
	[Export] public ItemData ExtraDrop { get; set; }
	[Export(PropertyHint.Range, "0,1")] public float ExtraDropChance { get; set; } = 0.5f;
	[Export] public Vector2I ExtraDropAmount { get; set; } = new(1, 1);

	[ExportGroup("Sounds")]
	[Export] public AudioStream HurtSound { get; set; }
	[Export] public AudioStream DeathSound { get; set; }
	[Export] public AudioStream AttackSound { get; set; }
}
