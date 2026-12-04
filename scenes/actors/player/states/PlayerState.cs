using Godot;
using TheForgottenQuest.StateMachines;

namespace TheForgottenQuest.Actors.PlayerStates;

/// <summary>Base for player states: gives typed access to the Player (the scene root that owns this node).</summary>
public partial class PlayerState : State
{
    protected Player Player { get; private set; }

    public override void _Ready() => Player = Owner as Player;

    /// <summary>Shared checks for states where the player stands or runs on the ground.</summary>
    protected bool TryLeaveGround()
    {
        if (Player.TryConsumeJump())
        {
            Machine.TransitionTo("Jump");
            return true;
        }
        if (!Player.IsOnFloor())
        {
            Machine.TransitionTo("Fall");
            return true;
        }
        if (Player.WantsToolUse())
        {
            Machine.TransitionTo("ToolUse");
            return true;
        }
        if (Player.WantsAttack())
        {
            Machine.TransitionTo("Attack");
            return true;
        }
        if (Player.WantsDash())
        {
            Machine.TransitionTo("Dash");
            return true;
        }
        return false;
    }
}
