using Godot;
using TheForgottenQuest.Autoload;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>Plays the death animation, then respawns at the last checkpoint.</summary>
public partial class PlayerDead : PlayerState
{
    [Export] public float RespawnDelay { get; set; } = 1.0f;
    [Export] public AudioStream DeathSound { get; set; }

    public override void Enter()
    {
        Player.InputLocked = true;
        Player.Velocity = Vector2.Zero;
        Player.Play(Player.AnimDeath);
        AudioManager.Instance.PlaySfx(DeathSound, false);
        GetTree().CreateTimer(RespawnDelay + 0.6).Timeout += SceneManager.Instance.RespawnAtCheckpoint;
    }

    public override void PhysicsUpdate(double delta)
    {
        Player.ApplyGravity(delta);
        Player.MoveAndSlide();
    }
}
