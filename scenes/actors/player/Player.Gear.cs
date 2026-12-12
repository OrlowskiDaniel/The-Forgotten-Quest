using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.Items;
using TheForgottenQuest.Utils;
using TheForgottenQuest.Vfx;

namespace TheForgottenQuest.Actors;

/// <summary>
/// The player's special gear from Merchant Orrin (Dark Forest):
///   - Windrunner Boots (ArmorData.MoveSpeedMultiplier): faster running, wind steps and afterimages
///   - Cloudstep Boots (ArmorData.ExtraJumps): jump again in the air (TryAirJump, used by Jump/Fall)
///   - Warden's Aegis (ArmorData.BlockCooldown): the first hit is blocked, then the ward recharges
///   - elemental weapons (WeaponData.Element): fire burns, frost slows, lightning chains to nearby enemies
/// </summary>
public partial class Player
{
    private void UpdateGear(double delta)
    {
        PlayerEquipment equipment = GameState.Instance.Equipment;
        if (IsOnFloor())
            _airJumpsLeft = equipment.ExtraJumps;
        UpdateSpeedTrail(delta, equipment);
        UpdateWard(delta, equipment);
    }

    // ---------- Windrunner Boots ----------

    private void UpdateSpeedTrail(double delta, PlayerEquipment equipment)
    {
        _gustCooldown -= delta;
        bool fast = equipment.SpeedMultiplier > 1.01f && IsOnFloor() && Mathf.Abs(Velocity.X) > RunSpeed * 1.05f;
        if (fast)
        {
            _stepFxLeft -= delta;
            if (_stepFxLeft <= 0)
            {
                _stepFxLeft = WindStepInterval;
                // The strip's wind blows to the right: flip it so it trails behind the runner.
                OneShotEffect step = OneShotEffect.Spawn(this, WindStepEffect, GlobalPosition + new Vector2(-Facing * 10, -10),
                    16f, Facing > 0, 0.8f, null, 0f, WindStepFrames);
                if (step != null)
                    step.ZIndex = ZIndex - 1;
            }
            _afterimageLeft -= delta;
            if (_afterimageLeft <= 0)
            {
                _afterimageLeft = 0.09;
                SpawnAfterimage();
            }
            if (!_wasFast && _gustCooldown <= 0)
            {
                _gustCooldown = 1.5;
                AudioManager.Instance.PlaySfx(WindGustSound);
            }
        }
        else
        {
            _stepFxLeft = 0;
        }
        _wasFast = fast;
    }

    /// <summary>A tinted copy of the current frame that fades where the hero just was.</summary>
    private void SpawnAfterimage()
    {
        Texture2D frame = Sprite.SpriteFrames?.GetFrameTexture(Sprite.Animation, Sprite.Frame);
        if (frame == null || GetTree().CurrentScene is not Node scene)
            return;
        var ghost = new Sprite2D
        {
            Texture = frame,
            FlipH = Sprite.FlipH,
            Offset = Sprite.Offset,
            Centered = Sprite.Centered,
            TextureFilter = TextureFilterEnum.Nearest,
            Modulate = AfterimageColor,
            ZIndex = ZIndex - 1,
        };
        scene.AddChild(ghost);
        ghost.GlobalPosition = Sprite.GlobalPosition;
        Tween fade = ghost.CreateTween();
        fade.TweenProperty(ghost, "modulate:a", 0f, 0.25);
        fade.TweenCallback(Callable.From(ghost.QueueFree));
    }

    // ---------- Cloudstep Boots ----------

    private void PlayAirJumpEffect()
    {
        AudioManager.Instance.PlaySfx(AirJumpSound);
        OneShotEffect puff = OneShotEffect.Spawn(this, AirJumpEffect, GlobalPosition + new Vector2(0, -2), 20f, false, 0.75f,
            null, 0f, AirJumpFrames);
        if (puff != null)
            puff.ZIndex = ZIndex - 1;
        // A short airy stretch so the second jump reads as a push off the cloud.
        Tween squash = CreateTween();
        Sprite.Scale = new Vector2(0.85f, 1.15f);
        squash.TweenProperty(Sprite, "scale", Vector2.One, 0.18).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    // ---------- Warden's Aegis ----------

    private void UpdateWard(double delta, PlayerEquipment equipment)
    {
        float cooldown = equipment.BlockCooldown;
        if (_wardCooldownLeft > 0)
            _wardCooldownLeft -= delta; // keeps counting while unworn, so swapping armour is no free reset
        if (cooldown <= 0)
        {
            _wardWorn = false;
            _wardReady = false;
            ShowWardGlints(false);
            return;
        }
        if (!_wardWorn)
        {
            _wardWorn = true;
            _wardReady = _wardCooldownLeft <= 0;
        }
        else if (!_wardReady && _wardCooldownLeft <= 0)
        {
            _wardReady = true;
            AudioManager.Instance.PlaySfx(WardRechargeSound, false);
            OneShotEffect pop = OneShotEffect.Spawn(this, WardRechargeEffect, GlobalPosition + new Vector2(0, -30), 15f, false, 0.8f,
                null, 0f, WardRechargeFrames);
            if (pop != null)
                pop.ZIndex = ZIndex + 1;
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "The Aegis ward is ready");
        }
        ShowWardGlints(_wardReady && !Health.IsDead);
    }

    /// <summary>Hurtbox.BlockHit: eats the hit while the ward is up.</summary>
    private bool TryWardBlock(Hitbox hitbox)
    {
        float cooldown = GameState.Instance.Equipment.BlockCooldown;
        if (!_wardReady || cooldown <= 0)
            return false;
        _wardReady = false;
        _wardCooldownLeft = cooldown;
        ShowWardGlints(false);

        AudioManager.Instance.PlaySfx(WardBlockSound, false);
        // The bubble in the strip sits 16 px above the frame centre: put it around the chest.
        OneShotEffect burst = OneShotEffect.Spawn(this, WardBlockEffect, GlobalPosition + new Vector2(-3, -14), 18f, false, 0.85f,
            null, 0f, WardBlockFrames);
        if (burst != null)
            burst.ZIndex = ZIndex + 1;
        Shake(HitShake * 1.5f, 0.15f);
        Tween flash = CreateTween();
        Sprite.SelfModulate = new Color(0.6f, 1.6f, 1.5f);
        flash.TweenProperty(Sprite, "self_modulate", Colors.White, 0.3);
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested,
            $"Blocked! The ward recharges in {cooldown:0} s");
        return true;
    }

    private void ShowWardGlints(bool show)
    {
        if (!show)
        {
            if (IsInstanceValid(_wardFx))
                _wardFx.Hide();
            return;
        }
        if (WardReadyEffect == null)
            return;
        if (!IsInstanceValid(_wardFx))
        {
            _wardFx = new AnimatedSprite2D
            {
                Name = "WardGlints",
                SpriteFrames = OneShotEffect.FramesFor(WardReadyEffect, 12f, WardReadyFrames, true),
                TextureFilter = TextureFilterEnum.Nearest,
                Position = new Vector2(0, -26),
                ZIndex = 1,
            };
            AddChild(_wardFx);
            _wardFx.Play("play");
        }
        _wardFx.Show();
    }

    // ---------- Elemental weapons ----------

    private void ApplyWeaponElement(WeaponData weapon, Hurtbox hurtbox, Vector2 at)
    {
        if (weapon == null || weapon.Element == WeaponElement.None || hurtbox.GetParent() is not Enemy enemy || enemy.IsDead)
            return;
        switch (weapon.Element)
        {
            case WeaponElement.Fire:
                OneShotEffect.Spawn(this, weapon.ElementHitEffect, at, 20f, Facing < 0, 0.7f, null, 0f, weapon.ElementHitFrames);
                enemy.ApplyBurn(weapon.ElementDuration, Mathf.RoundToInt(weapon.ElementPower), weapon.ElementStatusEffect,
                    weapon.ElementStatusFrames, weapon.ElementSound);
                break;
            case WeaponElement.Frost:
                OneShotEffect.Spawn(this, weapon.ElementHitEffect, at, 18f, false, 0.7f, null, 0f, weapon.ElementHitFrames);
                enemy.ApplyFreeze(weapon.ElementDuration, weapon.ElementPower, weapon.ElementStatusEffect, weapon.ElementStatusFrames);
                break;
            case WeaponElement.Lightning:
                OneShotEffect.Spawn(this, weapon.ElementHitEffect, at, 24f, Facing < 0, 0.7f, null, 0f, weapon.ElementHitFrames);
                ChainLightning(weapon, enemy);
                break;
        }
    }

    /// <summary>The bolt hops from the struck enemy to the nearest others in range, one after the other.</summary>
    private void ChainLightning(WeaponData weapon, Enemy first)
    {
        var hit = new HashSet<Enemy> { first };
        Enemy from = first;
        int damage = Mathf.Max(1, Mathf.RoundToInt(weapon.ElementPower)) + GameState.Instance.DamageBonus;
        for (int jump = 0; jump < weapon.ChainCount; jump++)
        {
            Enemy next = null;
            float best = weapon.ChainRange * weapon.ChainRange;
            foreach (Node node in GetTree().GetNodesInGroup(Groups.Enemies))
            {
                if (node is not Enemy candidate || candidate.IsDead || hit.Contains(candidate))
                    continue;
                float distance = from.GlobalPosition.DistanceSquaredTo(candidate.GlobalPosition);
                if (distance < best)
                {
                    best = distance;
                    next = candidate;
                }
            }
            if (next == null)
                return;
            hit.Add(next);
            Vector2 a = from.GlobalPosition + new Vector2(0, -14);
            Vector2 b = next.GlobalPosition + new Vector2(0, -14);
            DrawBolt(a, b);
            OneShotEffect.Spawn(this, weapon.ElementHitEffect, b, 24f, b.X < a.X, 0.6f, null, 0f, weapon.ElementHitFrames);
            AudioManager.Instance.PlaySfx(weapon.ElementSound);
            next.TakeElementDamage(damage);
            from = next;
        }
    }

    /// <summary>A jagged two-tone bolt between two points that flickers out.</summary>
    private void DrawBolt(Vector2 from, Vector2 to)
    {
        if (GetTree().CurrentScene is not Node scene)
            return;
        var points = new List<Vector2> { from };
        int segments = Mathf.Max(3, (int)(from.DistanceTo(to) / 10f));
        Vector2 normal = (to - from).Orthogonal().Normalized();
        for (int i = 1; i < segments; i++)
            points.Add(from.Lerp(to, i / (float)segments) + normal * (float)GD.RandRange(-6.0, 6.0));
        points.Add(to);

        var root = new Node2D { ZIndex = 20 };
        scene.AddChild(root);
        root.AddChild(new Line2D { Points = points.ToArray(), Width = 3f, DefaultColor = new Color(1f, 0.78f, 0.17f, 0.8f) });
        root.AddChild(new Line2D { Points = points.ToArray(), Width = 1f, DefaultColor = new Color(1f, 1f, 0.9f) });
        Tween fade = root.CreateTween();
        fade.TweenProperty(root, "modulate:a", 0.2f, 0.05);
        fade.TweenProperty(root, "modulate:a", 1f, 0.04);
        fade.TweenProperty(root, "modulate:a", 0f, 0.15);
        fade.TweenCallback(Callable.From(root.QueueFree));
    }
}
