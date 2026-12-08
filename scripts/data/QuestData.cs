using Godot;

namespace TheForgottenQuest.Data;

public enum QuestType
{
	Kill,
	Collect,
	Talk,
	/// <summary>Light torches / lanterns, press switches: counted with ReportProgress(Activate, id).</summary>
	Activate,
}

/// <summary>Definition of one quest. Create one .tres per quest in resources/quests/.</summary>
[GlobalClass]
public partial class QuestData : Resource
{
	[Export] public StringName Id { get; set; } = "";
	[Export] public string Title { get; set; } = "";
	[Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
	[Export] public QuestType Type { get; set; } = QuestType.Kill;
	/// <summary>Enemy id (or an enemy's QuestTag), item id or NPC id, depending on Type.
	/// Collect counts inventory items and story items (GameState.Items) with this id.</summary>
	[Export] public StringName TargetId { get; set; } = "";
	/// <summary>Shown in the journal instead of the raw TargetId ("slimes", "Elsa's necklace").</summary>
	[Export] public string TargetName { get; set; } = "";
	[Export] public int RequiredAmount { get; set; } = 1;

	[ExportGroup("Also collect")]
	/// <summary>Optional second objective: also carry this many of this inventory item ("3 spider fangs").</summary>
	[Export] public StringName AlsoCollectId { get; set; } = "";
	[Export] public string AlsoCollectName { get; set; } = "";
	[Export] public int AlsoCollectAmount { get; set; }
	public bool HasSecondObjective => !AlsoCollectId.IsEmpty && AlsoCollectAmount > 0;

	[ExportGroup("Turn in")]
	/// <summary>Npc.NpcId to return to when the objective is done. Empty = completes on its own.</summary>
	[Export] public StringName TurnInNpc { get; set; } = "";
	/// <summary>Shown in the HUD once the objective is done ("Return to Farmer Hugo").</summary>
	[Export] public string TurnInHint { get; set; } = "";
	/// <summary>Collect quests: take the collected items when the quest is handed in.</summary>
	[Export] public bool ConsumeItems { get; set; } = true;

	[ExportGroup("Rewards")]
	[Export] public int XpReward { get; set; }
	[Export] public ItemData ItemReward { get; set; }
	[Export] public int ItemRewardCount { get; set; } = 1;
	/// <summary>Story flag set on completion (e.g. "has_backpack" unlocks the backpack slots).</summary>
	[Export] public StringName RewardFlag { get; set; } = "";
	/// <summary>Journal text for a RewardFlag ("Leather backpack: 27 more slots").</summary>
	[Export] public string RewardFlagText { get; set; } = "";
}
