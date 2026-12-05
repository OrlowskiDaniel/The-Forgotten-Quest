using Godot;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Components;

/// <summary>
/// "I deal damage." Detects Hurtboxes on its collision mask and hits them.
/// Player weapon: layer player_hitbox, mask enemy_hurtbox. Enemy attack: layer enemy_hitbox, mask player_hurtbox.
/// Keep Monitoring off and enable it only during attack frames.
/// </summary>
[GlobalClass]
public partial class Hitbox : Area2D
{
    [Signal] public delegate void HitLandedEventHandler(Hurtbox hurtbox);

    [Export] public int Damage { get; set; } = 1;
    [Export] public float Knockback { get; set; } = 100f;

    public override void _Ready() => AreaEntered += OnAreaEntered;

    public void ApplyWeapon(WeaponData weapon)
    {
        if (weapon == null)
            return;
        Damage = weapon.Damage;
        Knockback = weapon.Knockback;
    }

    /// <summary>Lets a kind of hitbox skip some hurtboxes (Projectile skips IgnoresProjectiles).</summary>
    protected virtual bool CanHit(Hurtbox hurtbox) => true;

    private void OnAreaEntered(Area2D area)
    {
        if (area is Hurtbox hurtbox && CanHit(hurtbox) && hurtbox.ReceiveHit(this))
            EmitSignal(SignalName.HitLanded, hurtbox);
    }
}
