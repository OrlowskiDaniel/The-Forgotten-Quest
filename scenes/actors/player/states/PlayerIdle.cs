namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>Standing still on the ground.</summary>
public partial class PlayerIdle : PlayerState
{
    public override void Enter()
    {
        // Coming down from a jump: play the short landing squash first, then idle.
        Player.Play(Player.JustLanded ? Player.AnimLand : Player.AnimIdle);
        Player.JustLanded = false;
        Player.Sprite.AnimationFinished += OnAnimationFinished;
    }

    public override void Exit() => Player.Sprite.AnimationFinished -= OnAnimationFinished;

    private void OnAnimationFinished()
    {
        if (Player.Sprite.Animation == Player.AnimLand)
            Player.Play(Player.AnimIdle);
    }

    public override void PhysicsUpdate(double delta)
    {
        Player.ApplyGravity(delta);
        Player.ApplyHorizontalMovement(delta);
        Player.MoveAndSlide();

        if (TryLeaveGround())
            return;
        if (Player.GetMoveInput() != 0f)
            Machine.TransitionTo("Run");
    }
}
