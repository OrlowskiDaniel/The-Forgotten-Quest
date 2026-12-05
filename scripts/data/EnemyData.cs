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

	[ExportGroup("Drops")]
	/// <summary>Optional item dropped on death.</summary>
	[Export] public ItemData Drop { get; set; }
	[Export(PropertyHint.Range, "0,1")] public float DropChance { get; set; } = 0.5f;
	[Export] public Vector2I DropAmount { get; set; } = new(1, 1);

	[ExportGroup("Sounds")]
	[Export] public AudioStream HurtSound { get; set; }
	[Export] public AudioStream DeathSound { get; set; }
	[Export] public AudioStream AttackSound { get; set; }
}
