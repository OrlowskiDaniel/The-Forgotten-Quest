using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Levels;

/// <summary>
/// Root script for every level: starts the level music, clamps the player's camera to the level
/// and makes the start position the first checkpoint.
/// </summary>
public partial class Level : Node2D
{
    [Export] public AudioStream Music { get; set; }
    /// <summary>Camera limits in pixels (left, top, right, bottom).</summary>
    [Export] public Rect2I CameraBounds { get; set; } = new(0, 0, 640, 360);
    /// <summary>Optional dialogue shown once, the first time this level is entered (e.g. waking up).</summary>
    [Export] public DialogueData IntroDialogue { get; set; }
    [Export] public float IntroDelay { get; set; } = 1.0f;

    public override void _Ready()
    {
        AudioManager.Instance.PlayMusic(Music);

        if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return;

        if (player.GetNodeOrNull<Camera2D>("Camera2D") is { } camera)
        {
            camera.LimitLeft = CameraBounds.Position.X;
            camera.LimitTop = CameraBounds.Position.Y;
            camera.LimitRight = CameraBounds.End.X;
            camera.LimitBottom = CameraBounds.End.Y;
            camera.ResetSmoothing();
        }

        GameState state = GameState.Instance;
        if (string.IsNullOrEmpty(state.CheckpointScene))
        {
            state.CheckpointScene = SceneFilePath;
            state.CheckpointPosition = player.GlobalPosition;
        }

        StringName introFlag = $"intro_{SceneFilePath}";
        if (IntroDialogue != null && !state.StoryFlags.Contains(introFlag))
        {
            state.StoryFlags.Add(introFlag);
            GetTree().CreateTimer(IntroDelay).Timeout += () =>
            {
                if (IsInsideTree())
                    EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, IntroDialogue);
            };
        }
    }
}
