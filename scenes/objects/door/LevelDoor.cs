using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A door (or path) into another level: press interact to fade over to TargetLevel at the Marker2D
/// named SpawnPoint (group spawn_points). With RequiredQuest set the door only opens while that
/// quest is active or done; otherwise LockedDialogue is shown.
/// </summary>
[GlobalClass]
public partial class LevelDoor : Interactable
{
    [Export(PropertyHint.File, "*.tscn")] public string TargetLevel { get; set; } = "";
    [Export] public string SpawnPoint { get; set; } = "";
    [Export] public QuestData RequiredQuest { get; set; }
    [Export] public DialogueData LockedDialogue { get; set; }
    [Export] public AudioStream OpenSound { get; set; }
    [Export] public AudioStream LockedSound { get; set; }

    public override void _Ready()
    {
        base._Ready();
        Interacted += OnInteracted;
    }

    private bool IsOpen => RequiredQuest == null || QuestManager.Instance.IsActive(RequiredQuest.Id)
        || QuestManager.Instance.IsCompleted(RequiredQuest.Id);

    private void OnInteracted()
    {
        if (!IsOpen)
        {
            AudioManager.Instance.PlaySfx(LockedSound);
            if (LockedDialogue != null)
                EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, LockedDialogue);
            return;
        }
        if (string.IsNullOrEmpty(TargetLevel))
            return;
        AudioManager.Instance.PlaySfx(OpenSound, false);
        SceneManager.Instance.ChangeLevel(TargetLevel, SpawnPoint);
    }
}
