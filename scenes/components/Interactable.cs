using Godot;

namespace TheForgottenQuest.Components;

/// <summary>
/// Something the player can press E on (NPC, sign, door, chest). Put it on the interactables layer.
/// The player's interact Area2D (mask: interactables) calls SetFocused / Interact.
/// </summary>
[GlobalClass]
public partial class Interactable : Area2D
{
    [Signal] public delegate void InteractedEventHandler();

    /// <summary>Optional "E" prompt shown while the player is in range.</summary>
    [Export] public CanvasItem Prompt { get; set; }
    [Export] public bool Enabled { get; set; } = true;

    public override void _Ready()
    {
        if (Prompt != null)
            Prompt.Visible = false;
    }

    public void SetFocused(bool focused)
    {
        if (Prompt != null)
            Prompt.Visible = focused && Enabled;
    }

    public void Interact()
    {
        if (Enabled)
            EmitSignal(SignalName.Interacted);
    }
}
