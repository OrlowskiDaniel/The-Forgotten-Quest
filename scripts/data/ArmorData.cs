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

	[ExportGroup("Special")]
	/// <summary>Run speed × this while worn (1.3 = 30 % faster). Worn pieces multiply.</summary>
	[Export] public float MoveSpeedMultiplier { get; set; } = 1f;
	/// <summary>Extra jumps in the air (1 = double jump). Worn pieces add up.</summary>
	[Export] public int ExtraJumps { get; set; }
	/// <summary>Above 0: the first hit taken is blocked completely, then the ward recharges for this many seconds.</summary>
	[Export] public float BlockCooldown { get; set; }

	/// <summary>Extra lines for the inventory tooltip ("+30 % run speed").</summary>
	public string SpecialText
	{
		get
		{
			var lines = new System.Collections.Generic.List<string>();
			if (!Mathf.IsEqualApprox(MoveSpeedMultiplier, 1f))
				lines.Add($"+{Mathf.RoundToInt((MoveSpeedMultiplier - 1f) * 100f)}% run speed");
			if (ExtraJumps > 0)
				lines.Add(ExtraJumps == 1 ? "Double jump" : $"{ExtraJumps} extra jumps");
			if (BlockCooldown > 0)
				lines.Add($"Blocks a hit every {BlockCooldown:0} s");
			return string.Join("\n", lines);
		}
	}
}
