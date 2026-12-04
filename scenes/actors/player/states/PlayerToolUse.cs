using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>
/// Working with a tool (pickaxe, axe, shovel…) while Use (right mouse) is held: the chop animation
/// loops, skipping its wind-up after the first swing, and every swing turns the hitbox on during its
/// hit frames. The swing speed follows the tool's UseSpeed. The player stands still but may turn around.
/// </summary>
public partial class PlayerToolUse : PlayerState
{
    /// <summary>Frame the loop jumps back to after the first swing (skips the slow wind-up).</summary>
    [Export] public int LoopStartFrame { get; set; } = 1;
    /// <summary>A tool with this UseSpeed (seconds per swing) plays the animation at normal speed.</summary>
    [Export] public float ReferenceUseSpeed { get; set; } = 0.4f;
    [Export] public float MinSpeedScale { get; set; } = 0.6f;
    [Export] public float MaxSpeedScale { get; set; } = 1.8f;

    private StringName _animation;
    private float _baseSpeedScale = 1f;

    public override void Enter()
    {
        _animation = Player.StartToolSwing();
        _baseSpeedScale = Player.Sprite.SpeedScale;
        ToolData tool = GameState.Instance.CurrentWeapon as ToolData;
        float useSpeed = tool?.UseSpeed > 0 ? tool.UseSpeed : ReferenceUseSpeed;
        Player.Sprite.SpeedScale = Mathf.Clamp(ReferenceUseSpeed / useSpeed, MinSpeedScale, MaxSpeedScale);

        Player.Sprite.Play(_animation);
        Player.Sprite.Frame = 0;
        Player.Sprite.FrameChanged += OnFrameChanged;
        Player.Sprite.AnimationFinished += OnAnimationFinished;
        Player.HeldItem.Swinging = true;
        Player.PlaySwingSound();
    }

    public override void Exit()
    {
        Player.Sprite.SpeedScale = _baseSpeedScale;
        Player.HeldItem.Swinging = false;
        Player.Sprite.FrameChanged -= OnFrameChanged;
        Player.Sprite.AnimationFinished -= OnAnimationFinished;
        Player.SetAttackHitboxActive(false);
    }

    public override void PhysicsUpdate(double delta)
    {
        float input = Player.GetMoveInput();
        if (input != 0f)
            Player.SetFacing(input > 0 ? 1 : -1);
        Player.ApplyGravity(delta);
        Player.Velocity = new Vector2(Mathf.MoveToward(Player.Velocity.X, 0f, Player.Friction * (float)delta), Player.Velocity.Y);
        Player.MoveAndSlide();

        if (!Player.IsOnFloor())
            Machine.TransitionTo("Fall");
        else if (Player.WantsDash())
            Machine.TransitionTo("Dash");
        else if (Player.TryConsumeJump())
            Machine.TransitionTo("Jump");
    }

    private void OnFrameChanged() => Player.SetAttackHitboxActive(Player.IsHitFrame(_animation, Player.Sprite.Frame));

    private void OnAnimationFinished()
    {
        if (Player.KeepsToolUse() && Player.IsOnFloor())
        {
            // Loop: straight into the next swing without the wind-up frame.
            Player.StartToolSwing();
            Player.SetAttackHitboxActive(false);
            Player.Sprite.Play(_animation);
            Player.Sprite.Frame = Mathf.Min(LoopStartFrame, Player.Sprite.SpriteFrames.GetFrameCount(_animation) - 1);
            Player.HeldItem.Swinging = false;
            Player.HeldItem.Swinging = true; // new ribbon for the new swing
            Player.PlaySwingSound();
            return;
        }
        Machine.TransitionTo(Player.GetMoveInput() != 0f ? "Run" : "Idle");
    }
}
