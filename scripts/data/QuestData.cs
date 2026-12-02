using Godot;

namespace TheForgottenQuest.Data;

public enum QuestType
{
    Kill,
    Collect,
    Talk,
}

/// <summary>Definition of one quest. Create one .tres per quest in resources/quests/.</summary>
[GlobalClass]
public partial class QuestData : Resource
{
    [Export] public StringName Id { get; set; } = "";
    [Export] public string Title { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
    [Export] public QuestType Type { get; set; } = QuestType.Kill;
    /// <summary>Enemy id, item id or NPC id, depending on Type.</summary>
    [Export] public StringName TargetId { get; set; } = "";
    [Export] public int RequiredAmount { get; set; } = 1;
    [Export] public int XpReward { get; set; }
    [Export] public WeaponData ItemReward { get; set; }
}
