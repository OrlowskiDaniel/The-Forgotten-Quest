using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>Small floating "[E]" key hint above interactables. Shows the key currently bound to interact.</summary>
[GlobalClass]
public partial class InteractPrompt : Label
{
    [Export] public float BobHeight { get; set; } = 2f;
    [Export] public float BobSpeed { get; set; } = 4f;

    private float _baseY;
    private double _time;

    public override void _Ready()
    {
        _baseY = Position.Y;
        UpdateText();
        Settings.Instance.BindingsChanged += UpdateText;
    }

    public override void _ExitTree() => Settings.Instance.BindingsChanged -= UpdateText;

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _time += delta;
        Position = new Vector2(Position.X, _baseY + Mathf.Round(Mathf.Sin((float)_time * BobSpeed) * BobHeight));
    }

    private void UpdateText() => Text = Settings.GetPrimaryKeyName(InputActions.Interact);
}
