using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A door (or path) into another level: press interact to fade over to TargetLevel at the Marker2D
/// named SpawnPoint (group spawn_points). With RequiredQuest set the door only opens while that
/// quest is active or done; with RequiredFlag only once that story flag is set (e.g. a boss beaten);
/// otherwise LockedDialogue is shown. With no TargetLevel yet (the next chapter isn't built),
/// NoTargetDialogue is shown instead of travelling.
/// </summary>
[GlobalClass]
public partial class LevelDoor : Interactable
{
    [Export(PropertyHint.File, "*.tscn")] public string TargetLevel { get; set; } = "";
    [Export] public string SpawnPoint { get; set; } = "";
    [Export] public QuestData RequiredQuest { get; set; }
    [Export] public StringName RequiredFlag { get; set; } = "";
    [Export] public DialogueData NoTargetDialogue { get; set; }
    [Export] public DialogueData LockedDialogue { get; set; }
    [Export] public AudioStream OpenSound { get; set; }
    [Export] public AudioStream LockedSound { get; set; }

    public override void _Ready()
    {
        base._Ready();
        Interacted += OnInteracted;
    }

    private bool IsOpen => (RequiredQuest == null || QuestManager.Instance.IsActive(RequiredQuest.Id)
        || QuestManager.Instance.IsCompleted(RequiredQuest.Id))
        && (RequiredFlag.IsEmpty || GameState.Instance.StoryFlags.Contains(RequiredFlag));

    private void OnInteracted()
    {
        if (!IsOpen)
        {
            AudioManager.Instance.PlaySfx(LockedSound);
            if (LockedDialogue != null)
                EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, LockedDialogue);
            return;
        }
        if (string.IsNullOrEmpty(TargetLevel) || !ResourceLoader.Exists(TargetLevel))
        {
            if (NoTargetDialogue != null)
                EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, NoTargetDialogue);
            return;
        }
        AudioManager.Instance.PlaySfx(OpenSound, false);
        SceneManager.Instance.ChangeLevel(TargetLevel, SpawnPoint);
    }
}
