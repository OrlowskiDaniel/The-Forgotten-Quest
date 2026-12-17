using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>
/// One sword swing (the hitbox is only on during the active frames of the animation), or with a
/// staff in hand one spell cast: the projectile leaves the hand on the staff's ReleaseFrame.
/// The swing direction is fixed when it starts (the held direction key, else the current facing):
/// moving during the swing never flips the player, and on the ground he only takes small steps
/// instead of sliding on at running speed. Staffs and bows keep facing the cursor instead.
/// </summary>
public partial class PlayerAttack : PlayerState
{
    /// <summary>Top speed while swinging on the ground, as a fraction of RunSpeed: committed but not frozen.</summary>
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
        else
        {
            float input = Player.GetMoveInput(); // swing the way the player is pushing
            if (input != 0f)
                Player.SetFacing(input > 0 ? 1 : -1);
        }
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
        if (Player.IsOnFloor())
            Player.ApplyHorizontalMovement(delta, 1f, MoveMultiplier, turn: false);
        else
            Player.ApplyHorizontalMovement(delta, Player.AirControl, turn: false); // keep the jump's momentum
        if (_staff != null && !_released)
            Player.FaceAim(); // keep aiming while drawing / charging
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
