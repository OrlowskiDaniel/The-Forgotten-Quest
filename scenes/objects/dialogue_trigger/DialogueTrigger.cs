using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Objects;

/// <summary>An Interactable that just shows a dialogue: signs, locked doors, notes, statues.</summary>
[GlobalClass]
public partial class DialogueTrigger : Interactable
{
    [Export] public DialogueData Dialogue { get; set; }

    public override void _Ready()
    {
        base._Ready();
        Interacted += () =>
        {
            if (Dialogue != null)
                EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, Dialogue);
        };
    }
}
