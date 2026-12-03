using Godot;
namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>One sword swing. The hitbox is only on during the active frames of the animation.</summary>
public partial class PlayerAttack : PlayerState
{
    /// <summary>Movement while swinging, so attacks feel committed but not frozen.</summary>
    [Godot.Export] public float MoveMultiplier { get; set; } = 0.3f;

    private StringName _animation;

    public override void Enter()
    {
        _animation = Player.StartAttack();
        Player.Sprite.Play(_animation);
        Player.Sprite.Frame = 0;
        Player.Sprite.FrameChanged += OnFrameChanged;
        Player.Sprite.AnimationFinished += OnAnimationFinished;
        Player.HeldItem.Swinging = true;
        Player.PlaySwingSound();
    }

    public override void Exit()
    {
        Player.HeldItem.Swinging = false;
        Player.Sprite.FrameChanged -= OnFrameChanged;
        Player.Sprite.AnimationFinished -= OnAnimationFinished;
        Player.SetAttackHitboxActive(false);
    }

    public override void PhysicsUpdate(double delta)
    {
        Player.ApplyGravity(delta);
        Player.ApplyHorizontalMovement(delta, MoveMultiplier);
        Player.MoveAndSlide();
    }

    private void OnFrameChanged() => Player.SetAttackHitboxActive(Player.IsHitFrame(_animation, Player.Sprite.Frame));

    private void OnAnimationFinished()
    {
        Player.OpenComboWindow();
        if (!Player.IsOnFloor())
            Machine.TransitionTo("Fall");
        else
            Machine.TransitionTo(Player.GetMoveInput() != 0f ? "Run" : "Idle");
    }
}
