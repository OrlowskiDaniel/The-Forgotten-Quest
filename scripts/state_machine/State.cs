using Godot;

namespace TheForgottenQuest.StateMachines;

/// <summary>Base class for one state. Concrete states live next to their actor (e.g. scenes/actors/player/states/).</summary>
[GlobalClass]
public partial class State : Node
{
    public StateMachine Machine { get; set; }

    public virtual void Enter() { }
    public virtual void Exit() { }
    public virtual void Update(double delta) { }
    public virtual void PhysicsUpdate(double delta) { }
    public virtual void HandleInput(InputEvent @event) { }
}
