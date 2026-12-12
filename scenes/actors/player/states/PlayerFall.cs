namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>Falling. Coyote time still allows a jump right after walking off a ledge; Cloudstep Boots allow an air jump.</summary>
public partial class PlayerFall : PlayerState
{
    public override void Enter() => Player.Play(Player.AnimFall);

    public override void PhysicsUpdate(double delta)
    {
        Player.ApplyGravity(delta);
        Player.ApplyHorizontalMovement(delta, Player.AirControl);
        Player.MoveAndSlide();

        if (Player.TryConsumeJump() || Player.TryAirJump())
            Machine.TransitionTo("Jump");
        else if (Player.WantsAttack())
            Machine.TransitionTo("Attack");
        else if (Player.WantsDash())
            Machine.TransitionTo("Dash");
        else if (Player.IsOnFloor())
        {
            Player.JustLanded = true;
            Machine.TransitionTo(Player.GetMoveInput() != 0f ? "Run" : "Idle");
        }
    }
}
