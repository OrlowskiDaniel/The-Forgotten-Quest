using Godot;

namespace TheForgottenQuest.Data;

/// <summary>One conversation. Create one .tres per conversation in resources/dialogue/.</summary>
[GlobalClass]
public partial class DialogueData : Resource
{
    [Export] public string SpeakerName { get; set; } = "";
    [Export] public Texture2D Portrait { get; set; }
    [Export] public string[] Lines { get; set; } = System.Array.Empty<string>();
    /// <summary>Optional: quest started when the dialogue ends.</summary>
    [Export] public QuestData GivesQuest { get; set; }
    /// <summary>Optional: quest completed when the dialogue ends (e.g. a Talk quest).</summary>
    [Export] public QuestData CompletesQuest { get; set; }
}
