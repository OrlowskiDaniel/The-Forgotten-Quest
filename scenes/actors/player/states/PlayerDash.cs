using Godot;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>Quick burst in the facing direction (or the held direction). No gravity while dashing.</summary>
public partial class PlayerDash : PlayerState
{
    [Export] public AudioStream DashSound { get; set; }

    private double _timeLeft;
    private int _direction;

    public override void Enter()
    {
        float input = Player.GetMoveInput();
        _direction = input != 0f ? (input > 0 ? 1 : -1) : Player.Facing;
        Player.SetFacing(_direction);
        _timeLeft = Player.DashTime;
        Player.StartDashCooldown();
        Player.Play(Player.AnimDash);
        Player.Sprite.Frame = 0;
        TheForgottenQuest.Autoload.AudioManager.Instance.PlaySfx(DashSound);
    }

    public override void PhysicsUpdate(double delta)
    {
        Player.Velocity = new Vector2(_direction * Player.DashSpeed, 0);
        Player.MoveAndSlide();

        _timeLeft -= delta;
        if (_timeLeft > 0 && !Player.IsOnWall())
            return;

        Player.Velocity = new Vector2(_direction * Player.RunSpeed, 0);
        if (!Player.IsOnFloor())
            Machine.TransitionTo("Fall");
        else
            Machine.TransitionTo(Player.GetMoveInput() != 0f ? "Run" : "Idle");
    }
}
