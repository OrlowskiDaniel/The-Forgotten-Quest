using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>
/// One sword swing (the hitbox is only on during the active frames of the animation), or with a
/// staff in hand one spell cast: the projectile leaves the hand on the staff's ReleaseFrame.
/// </summary>
public partial class PlayerAttack : PlayerState
{
    /// <summary>Movement while swinging, so attacks feel committed but not frozen.</summary>
    [Godot.Export] public float MoveMultiplier { get; set; } = 0.3f;

    private StringName _animation;
    private StaffData _staff;
    private bool _released;

    public override void Enter()
    {
        _staff = GameState.Instance.CurrentWeapon as StaffData;
        _released = false;
        _animation = Player.StartAttack();
        if (_staff != null)
            Player.FaceAim(); // cast towards the cursor
        Player.Sprite.Play(_animation);
        Player.Sprite.Frame = 0;
        Player.Sprite.FrameChanged += OnFrameChanged;
        Player.Sprite.AnimationFinished += OnAnimationFinished;
        Player.HeldItem.Swinging = _staff == null;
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

    private void OnFrameChanged()
    {
        if (_staff == null)
        {
            Player.SetAttackHitboxActive(Player.IsHitFrame(_animation, Player.Sprite.Frame));
            return;
        }
        if (!_released && Player.Sprite.Frame >= _staff.ReleaseFrame)
        {
            _released = true;
            Player.CastSpell(_staff);
        }
    }

    private void OnAnimationFinished()
    {
        Player.OpenComboWindow();
        if (!Player.IsOnFloor())
            Machine.TransitionTo("Fall");
        else
            Machine.TransitionTo(Player.GetMoveInput() != 0f ? "Run" : "Idle");
    }
}
