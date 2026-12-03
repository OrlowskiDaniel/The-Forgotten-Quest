using Godot;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>Short knockback after taking a hit. The sprite blinks while the hurtbox is invulnerable.</summary>
public partial class PlayerHurt : PlayerState
{
    [Export] public float Duration { get; set; } = 0.3f;
    [Export] public float KnockbackUp { get; set; } = -120f;
    [Export] public float BlinkInterval { get; set; } = 0.08f;

    private double _timeLeft;

    public override void Enter()
    {
        _timeLeft = Duration;
        Player.Play(Player.AnimHurt);

        float direction = Player.LastHitBy != null
            ? Mathf.Sign(Player.GlobalPosition.X - Player.LastHitBy.GlobalPosition.X)
            : -Player.Facing;
        if (direction == 0)
            direction = -Player.Facing;
        Player.Velocity = new Vector2(direction * Player.KnockbackTaken, KnockbackUp);

        // Blink for the whole invulnerability time, not just this state.
        Tween blink = Player.CreateTween().SetLoops(Mathf.Max(1, (int)(Player.Hurtbox.InvulnerabilityTime / (BlinkInterval * 2))));
        blink.TweenProperty(Player.Sprite, "modulate:a", 0.3f, BlinkInterval);
        blink.TweenProperty(Player.Sprite, "modulate:a", 1f, BlinkInterval);
    }

    public override void PhysicsUpdate(double delta)
    {
        Player.ApplyGravity(delta);
        Player.MoveAndSlide();

        _timeLeft -= delta;
        if (_timeLeft <= 0)
            Machine.TransitionTo(Player.IsOnFloor() ? "Idle" : "Fall");
    }
}
