namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>Running on the ground.</summary>
public partial class PlayerRun : PlayerState
{
    public override void Enter() => Player.Play(Player.AnimRun);

    public override void PhysicsUpdate(double delta)
    {
        Player.ApplyGravity(delta);
        Player.ApplyHorizontalMovement(delta);
        Player.MoveAndSlide();

        if (TryLeaveGround())
            return;
        if (Player.GetMoveInput() == 0f && Godot.Mathf.IsZeroApprox(Player.Velocity.X))
            Machine.TransitionTo("Idle");
    }
}
