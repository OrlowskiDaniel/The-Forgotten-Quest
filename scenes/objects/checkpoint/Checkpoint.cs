using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Autoload;

namespace TheForgottenQuest.Objects;

/// <summary>Campfire checkpoint: lights up when the player touches it, saves the respawn point and heals.</summary>
public partial class Checkpoint : Area2D
{
    [Export] public AudioStream ActivateSound { get; set; }

    private AnimatedSprite2D _sprite;

    private bool IsActive
    {
        get
        {
            GameState state = GameState.Instance;
            return state.CheckpointScene == SceneManager.Instance.LevelPathOf(this) && state.CheckpointPosition.IsEqualApprox(GlobalPosition);
        }
    }

    public override void _Ready()
    {
        AddToGroup(Utils.Groups.Checkpoints);
        _sprite = GetNode<AnimatedSprite2D>("Sprite");
        _sprite.Play(IsActive ? "lit" : "unlit");
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is not Player player)
            return;
        player.Health.Heal(player.Health.MaxHealth);
        if (IsActive)
            return;

        GameState state = GameState.Instance;
        state.CheckpointScene = SceneManager.Instance.LevelPathOf(this);
        state.CheckpointPosition = GlobalPosition;
        _sprite.Play("lit");
        AudioManager.Instance.PlaySfx(ActivateSound, false);
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "Checkpoint reached - game saved");
        SaveManager.Instance.RequestSave();
    }
}
