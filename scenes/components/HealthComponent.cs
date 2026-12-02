using Godot;

namespace TheForgottenQuest.Components;

/// <summary>Health for any actor. A Hurtbox forwards damage here; the actor listens to Died.</summary>
[GlobalClass]
public partial class HealthComponent : Node
{
    [Signal] public delegate void HealthChangedEventHandler(int current, int max);
    [Signal] public delegate void DiedEventHandler();

    [Export] public int MaxHealth { get; set; } = 3;

    public int Current { get; private set; }
    public bool IsDead => Current <= 0;

    public override void _Ready() => Current = MaxHealth;

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0)
            return;
        SetCurrent(Current - amount);
        if (IsDead)
            EmitSignal(SignalName.Died);
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;
        SetCurrent(Current + amount);
    }

    /// <summary>Use when stats come from data (EnemyData) or after a level-up.</summary>
    public void Reset(int maxHealth)
    {
        MaxHealth = maxHealth;
        SetCurrent(maxHealth);
    }

    private void SetCurrent(int value)
    {
        Current = Mathf.Clamp(value, 0, MaxHealth);
        EmitSignal(SignalName.HealthChanged, Current, MaxHealth);
    }
}
