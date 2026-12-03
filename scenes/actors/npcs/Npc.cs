using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Actors;

/// <summary>
/// A talkable character. Plays its idle animation, turns towards the player in range and
/// opens FirstDialogue the first time (RepeatDialogue afterwards). Talking also counts for Talk quests.
/// </summary>
public partial class Npc : Node2D
{
    /// <summary>Used for the "talked to" story flag and Talk quests (QuestData.TargetId).</summary>
    [Export] public StringName NpcId { get; set; } = "";
    [Export] public DialogueData FirstDialogue { get; set; }
    /// <summary>Optional. Shown after the first talk; falls back to FirstDialogue.</summary>
    [Export] public DialogueData RepeatDialogue { get; set; }
    /// <summary>Which way the sprite sheet faces when not flipped.</summary>
    [Export] public bool SpriteFacesRight { get; set; } = true;
    [Export] public bool TurnTowardsPlayer { get; set; } = true;

    private AnimatedSprite2D _sprite;
    private Interactable _interactable;

    public StringName TalkedFlag => $"talked_{NpcId}";

    public override void _Ready()
    {
        _sprite = GetNode<AnimatedSprite2D>("Sprite");
        _interactable = GetNode<Interactable>("Interactable");
        _interactable.Interacted += OnInteracted;
        _sprite.Play();
    }

    private void OnInteracted()
    {
        GameState state = GameState.Instance;
        bool firstTime = !state.StoryFlags.Contains(TalkedFlag);
        DialogueData dialogue = firstTime || RepeatDialogue == null ? FirstDialogue : RepeatDialogue;
        if (dialogue == null)
            return;

        if (TurnTowardsPlayer && GetTree().GetFirstNodeInGroup(Groups.Player) is Node2D player)
        {
            bool playerIsRight = player.GlobalPosition.X > GlobalPosition.X;
            _sprite.FlipH = playerIsRight != SpriteFacesRight;
        }

        state.StoryFlags.Add(TalkedFlag);
        EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, dialogue);
        QuestManager.Instance.ReportProgress(QuestType.Talk, NpcId);
    }
}
