using System.Collections.Generic;
using Godot;

namespace TheForgottenQuest.StateMachines;

/// <summary>Holds its States as child nodes and forwards the game loop to the active one.</summary>
[GlobalClass]
public partial class StateMachine : Node
{
    [Signal] public delegate void StateChangedEventHandler(StringName from, StringName to);

    [Export] public State InitialState { get; set; }

    public State Current { get; private set; }

    private readonly Dictionary<StringName, State> _states = new();

    public override void _Ready()
    {
        foreach (Node child in GetChildren())
        {
            if (child is State state)
            {
                state.Machine = this;
                _states[state.Name] = state;
                Current ??= state; // first child is the fallback initial state
            }
        }

        if (InitialState != null)
            Current = InitialState;
        Current?.Enter();
    }

    public override void _Process(double delta) => Current?.Update(delta);
    public override void _PhysicsProcess(double delta) => Current?.PhysicsUpdate(delta);
    public override void _UnhandledInput(InputEvent @event) => Current?.HandleInput(@event);

    /// <summary>Switch to the child state with this node name.</summary>
    public void TransitionTo(StringName stateName)
    {
        if (!_states.TryGetValue(stateName, out State next))
        {
            GD.PushError($"{Owner?.Name}: state \"{stateName}\" does not exist.");
            return;
        }
        if (next == Current)
            return;

        StringName from = Current?.Name ?? new StringName();
        Current?.Exit();
        Current = next;
        Current.Enter();
        EmitSignal(SignalName.StateChanged, from, Current.Name);
    }
}
