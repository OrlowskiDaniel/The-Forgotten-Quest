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

    /// <summary>Optional: return true to block this hit completely (the player's Warden's Aegis).
    /// A blocked hit does no damage and no Hurt, but still counts as landed (projectiles break on it).</summary>
    public System.Func<Hitbox, bool> BlockHit { get; set; }

    /// <summary>True when the last landed hit was blocked: attackers skip their on-hit extras (poison).</summary>
    public bool LastHitBlocked { get; private set; }

    /// <summary>Invulnerability after a blocked hit, so touching the enemy doesn't burn the ward again at once.</summary>
    [Export] public float BlockInvulnerabilityTime { get; set; } = 0.6f;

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
        LastHitBlocked = BlockHit?.Invoke(hitbox) ?? false;
        if (LastHitBlocked)
        {
            _invulnerableLeft = BlockInvulnerabilityTime;
            return true;
        }
        Health.TakeDamage(DamageModifier?.Invoke(hitbox.Damage) ?? hitbox.Damage);
        _invulnerableLeft = InvulnerabilityTime;
        EmitSignal(SignalName.Hurt, hitbox);
        return true;
    }
}
