using Godot;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>Going up. Releasing jump early cuts the jump short (variable jump height).</summary>
public partial class PlayerJump : PlayerState
{
    public override void Enter()
    {
        Player.Play(Player.AnimJump);
        Player.Sprite.Frame = 0; // also restarts it for an air jump straight out of a jump
    }

    public override void PhysicsUpdate(double delta)
    {
        if (Input.IsActionJustReleased(InputActions.Jump) && Player.Velocity.Y < 0)
            Player.Velocity = new Vector2(Player.Velocity.X, Player.Velocity.Y * Player.JumpCutMultiplier);

        Player.ApplyGravity(delta);
        Player.ApplyHorizontalMovement(delta, Player.AirControl);
        Player.MoveAndSlide();

        if (Player.TryAirJump())
            Enter(); // Cloudstep Boots: a fresh jump from mid-air
        else if (Player.WantsAttack())
            Machine.TransitionTo("Attack");
        else if (Player.WantsDash())
            Machine.TransitionTo("Dash");
        else if (Player.Velocity.Y >= 0)
            Machine.TransitionTo("Fall");
    }
}
