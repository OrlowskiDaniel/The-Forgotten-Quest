using Godot;

namespace TheForgottenQuest.Components;

/// <summary>
/// "I can be hit." Forwards damage to a HealthComponent and handles invulnerability time.
/// Layer: player_hurtbox or enemy_hurtbox. Needs no mask (the Hitbox does the detecting).
/// </summary>
[GlobalClass]
public partial class Hurtbox : Area2D
{
    /// <summary>The actor uses this for knockback (direction = away from hitbox) and hit flash.</summary>
    [Signal] public delegate void HurtEventHandler(Hitbox hitbox);

    [Export] public HealthComponent Health { get; set; }
    [Export] public float InvulnerabilityTime { get; set; } = 0.8f;
    /// <summary>Spells fly through (e.g. trees: only axes may hit them, a fire bolt should not burst on a trunk).</summary>
    [Export] public bool IgnoresProjectiles { get; set; }

    public bool IsInvulnerable => _invulnerableLeft > 0;

    /// <summary>Optional: changes incoming damage (the player's armour sets this to reduce hits).</summary>
    public System.Func<int, int> DamageModifier { get; set; }

    private double _invulnerableLeft;

    public override void _PhysicsProcess(double delta)
    {
        if (_invulnerableLeft > 0)
            _invulnerableLeft -= delta;
    }

    /// <summary>Returns true if the hit was applied.</summary>
    public bool ReceiveHit(Hitbox hitbox)
    {
        if (IsInvulnerable || Health == null || Health.IsDead)
            return false;
        Health.TakeDamage(DamageModifier?.Invoke(hitbox.Damage) ?? hitbox.Damage);
        _invulnerableLeft = InvulnerabilityTime;
        EmitSignal(SignalName.Hurt, hitbox);
        return true;
    }
}
