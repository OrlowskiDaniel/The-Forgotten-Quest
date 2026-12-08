using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.Levels;
using TheForgottenQuest.Objects;
using TheForgottenQuest.Utils;
using TheForgottenQuest.Vfx;

namespace TheForgottenQuest.Actors;

/// <summary>
/// Mini-boss of the Dark Forest: a huge corrupted tree rooted at the east end of the arena.
///
/// Phase 1 (health above 2/3): branch sweeps in front of it and single roots under the player.
/// Phase 2 (above 1/3): faster, three roots at a time and it summons Dark Slimes.
/// Phase 3: its bark hardens (hits do nothing) and it rains roots on the player; after every volley
///   its crystal heart glows for WeakSpotTime: only then can it be hurt.
/// Every attack is telegraphed (glowing ground, a red sweep area) so it can be dodged.
///
/// It waits until BossArena calls Activate(). Defeating it sets DefeatedFlag, counts as a Kill
/// (Id "forest_guardian") and gives Reward. Animations: idle (loop), attack, death (optional).
/// Children (in the scene): Sprite, HealthComponent, Hurtbox, ContactHitbox, Body (StaticBody2D).
/// </summary>
public partial class ForestGuardian : Node2D
{
    [Signal] public delegate void HealthChangedEventHandler(int current, int max);
    [Signal] public delegate void DefeatedEventHandler();
    [Signal] public delegate void PhaseChangedEventHandler(int phase);

    [Export] public string DisplayName { get; set; } = "The Forest Guardian";
    [Export] public StringName Id { get; set; } = "forest_guardian";
    [Export] public int MaxHealth { get; set; } = 60;
    [Export] public int BranchDamage { get; set; } = 2;
    [Export] public int RootDamage { get; set; } = 2;
    [Export] public int XpReward { get; set; } = 80;
    [Export] public StringName DefeatedFlag { get; set; } = "forest_guardian_defeated";
    [Export] public ItemData Reward { get; set; }

    [ExportGroup("Attacks")]
    [Export] public Texture2D RootTexture { get; set; }
    [Export] public PackedScene SummonScene { get; set; }
    [Export] public int MaxSummons { get; set; } = 3;
    /// <summary>Seconds between attacks per phase (1, 2, 3).</summary>
    [Export] public Vector3 AttackInterval { get; set; } = new(2.6f, 1.9f, 1.5f);
    [Export] public float BranchTelegraph { get; set; } = 0.75f;
    [Export] public float RootTelegraph { get; set; } = 0.85f;
    /// <summary>The branch sweep reaches this far in front of the trunk.</summary>
    [Export] public float BranchReach { get; set; } = 150f;
    [Export] public float WeakSpotTime { get; set; } = 2.4f;
    /// <summary>Where the crystal heart sits, relative to the feet (facing left).</summary>
    [Export] public Vector2 HeartOffset { get; set; } = new(-6, -78);

    [ExportGroup("Sounds")]
    [Export] public AudioStream RoarSound { get; set; }
    [Export] public AudioStream TelegraphSound { get; set; }
    [Export] public AudioStream SlamSound { get; set; }
    [Export] public AudioStream HurtSound { get; set; }
    [Export] public AudioStream ArmorSound { get; set; }
    [Export] public AudioStream DeathSound { get; set; }

    /// <summary>The arena's floor span: roots never come up outside it. Set by BossArena.</summary>
    public Vector2 ArenaSpan { get; set; } = new(-400, 0);
    public int Phase { get; private set; } = 1;
    public bool IsDead { get; private set; }
    public HealthComponent Health => _health;

    private AnimatedSprite2D _sprite;
    private HealthComponent _health;
    private Hurtbox _hurtbox;
    private Hitbox _contact;
    private Hitbox _branch;
    private ColorRect _branchWarning;
    private PointLight2D _heartLight;
    private Node2D _player;
    private bool _active;
    private bool _busy;
    private double _cooldown = 1.5;
    private double _weakLeft;
    private bool _armorHinted;
    private int _attackCount;
    private readonly List<Node> _summons = new();
    private Tween _flash;

    private bool IsArmored => Phase == 3 && _weakLeft <= 0;

    public override void _Ready()
    {
        if (GameState.Instance.StoryFlags.Contains(DefeatedFlag))
        {
            QueueFree();
            return;
        }
        _sprite = GetNode<AnimatedSprite2D>("Sprite");
        _health = GetNode<HealthComponent>("HealthComponent");
        _hurtbox = GetNode<Hurtbox>("Hurtbox");
        _contact = GetNode<Hitbox>("ContactHitbox");
        _health.Reset(MaxHealth);
        _health.HealthChanged += (current, max) =>
        {
            EmitSignal(SignalName.HealthChanged, current, max);
            UpdatePhase();
        };
        _health.Died += Die;
        _hurtbox.DamageModifier = damage => IsArmored ? 0 : damage;
        _hurtbox.Hurt += OnHurt;
        _contact.Damage = BranchDamage;
        _sprite.Play("idle");
        _sprite.AnimationFinished += BackToIdle;

        // Branch sweep: a long low hitbox in front of the trunk, with a red warning area.
        _branch = new Hitbox
        {
            Damage = BranchDamage,
            Knockback = 220f,
            CollisionLayer = CollisionLayers.EnemyHitbox,
            CollisionMask = CollisionLayers.PlayerHurtbox,
            Monitorable = false,
            Monitoring = false,
        };
        _branch.AddChild(new CollisionShape2D
        {
            Position = new Vector2(-BranchReach * 0.5f - 20f, -22),
            Shape = new RectangleShape2D { Size = new Vector2(BranchReach, 44) },
        });
        AddChild(_branch);
        _branchWarning = new ColorRect
        {
            Position = new Vector2(-BranchReach - 20f, -6),
            Size = new Vector2(BranchReach, 6),
            Color = new Color(0.9f, 0.15f, 0.2f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 2,
        };
        AddChild(_branchWarning);

        _heartLight = new PointLight2D
        {
            Texture = Levels.Level.MakeLightTexture(48),
            Color = new Color("8f62df"),
            Position = HeartOffset,
            Energy = 0.5f,
            BlendMode = Light2D.BlendModeEnum.Add,
        };
        AddChild(_heartLight);
    }

    /// <summary>Called by the arena when the player walks in: the fight begins.</summary>
    public void Activate()
    {
        if (_active || IsDead)
            return;
        _active = true;
        _cooldown = 1.2;
        AudioManager.Instance.PlaySfx(RoarSound, false);
        if (GetTree().GetFirstNodeInGroup(Groups.Player) is Player player)
            player.Shake(4f, 0.6f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_active || IsDead)
            return;
        _player ??= GetTree().GetFirstNodeInGroup(Groups.Player) as Node2D;
        DealContactDamage();

        // The heart pulses; in phase 3 it blazes while vulnerable.
        float pulse = 0.5f + 0.5f * Mathf.Sin((float)Time.GetTicksMsec() / 160f);
        if (_weakLeft > 0)
        {
            _weakLeft -= delta;
            _heartLight.Energy = 1.6f + pulse;
            _heartLight.TextureScale = 1.6f;
        }
        else
        {
            _heartLight.Energy = Phase == 3 ? 0.25f : 0.5f + 0.3f * pulse;
            _heartLight.TextureScale = 1f;
        }

        if (_busy || GameState.Instance.Health <= 0)
            return;
        _cooldown -= delta;
        if (_cooldown > 0)
            return;
        _cooldown = Phase switch { 1 => AttackInterval.X, 2 => AttackInterval.Y, _ => AttackInterval.Z };
        ChooseAttack();
    }

    // ---------- Attacks ----------

    private async void ChooseAttack()
    {
        _busy = true;
        _attackCount++;
        float dx = _player != null ? _player.GlobalPosition.X - GlobalPosition.X : -100f;
        bool close = dx > -BranchReach - 30f;

        switch (Phase)
        {
            case 1:
                if (close && _attackCount % 2 == 1)
                    await BranchSweep();
                else
                    await Roots(1, 0f);
                break;
            case 2:
                if (_attackCount % 3 == 0 && CountSummons() < MaxSummons)
                    await Summon(2);
                else if (close && _attackCount % 2 == 0)
                    await BranchSweep();
                else
                    await Roots(3, 56f);
                break;
            default:
                // Dodge the volley, then strike the glowing heart.
                if (close)
                    await BranchSweep();
                if (!IsInstanceValid(this) || IsDead)
                    return;
                await Roots(4, 48f);
                if (!IsInstanceValid(this) || IsDead)
                    return;
                await Roots(3, 64f);
                if (!IsInstanceValid(this) || IsDead)
                    return;
                OpenWeakSpot();
                break;
        }
        if (IsInstanceValid(this))
            _busy = false;
    }

    private async System.Threading.Tasks.Task BranchSweep()
    {
        PlayOnce("attack");
        AudioManager.Instance.PlaySfx(TelegraphSound);
        // Warning: the swept ground glows red, faster and faster.
        Tween warn = CreateTween();
        warn.TweenProperty(_branchWarning, "color:a", 0.65f, BranchTelegraph * 0.5f);
        warn.TweenProperty(_branchWarning, "color:a", 0.25f, BranchTelegraph * 0.25f);
        warn.TweenProperty(_branchWarning, "color:a", 0.8f, BranchTelegraph * 0.25f);
        if (!await Wait(BranchTelegraph))
            return;
        _branchWarning.Color = _branchWarning.Color with { A = 0f };
        _branch.SetDeferred(Area2D.PropertyName.Monitoring, true);
        AudioManager.Instance.PlaySfx(SlamSound);
        if (_player is Player player)
            player.Shake(3f, 0.25f);
        SpawnSweepDust();
        if (!await Wait(0.3f))
            return;
        _branch.SetDeferred(Area2D.PropertyName.Monitoring, false);
        if (!await Wait(0.35f))
            return;
    }

    private async System.Threading.Tasks.Task Roots(int count, float spacing)
    {
        if (_player == null || GetParent() is not Node parent)
            return;
        AudioManager.Instance.PlaySfx(TelegraphSound);
        float centre = _player.GlobalPosition.X;
        float telegraph = Phase == 3 ? RootTelegraph * 0.85f : RootTelegraph;
        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * spacing;
            float x = Mathf.Clamp(centre + offset, ArenaSpan.X + 12f, ArenaSpan.Y - 12f);
            RootSpike.Spawn(parent, RootTexture, new Vector2(x, GlobalPosition.Y), telegraph, RootDamage);
        }
        if (!await Wait(telegraph + 0.2f))
            return;
        AudioManager.Instance.PlaySfx(SlamSound);
        if (!await Wait(0.45f))
            return;
    }

    private async System.Threading.Tasks.Task Summon(int count)
    {
        if (SummonScene == null || GetParent() is not Node parent)
            return;
        PlayOnce("attack");
        AudioManager.Instance.PlaySfx(RoarSound);
        if (!await Wait(0.5f))
            return;
        for (int i = 0; i < count && CountSummons() < MaxSummons; i++)
        {
            var slime = SummonScene.Instantiate<Node2D>();
            if (slime is Enemy enemy)
                enemy.NoDrops = true;
            slime.Position = parent is Node2D p2 ? GlobalPosition - p2.GlobalPosition + new Vector2(-60 - 36 * i, -4) : GlobalPosition;
            parent.AddChild(slime);
            OneShotEffect.Spawn(this, GD.Load<Texture2D>("res://assets/art/vfx/combat/death_poof.png"),
                slime.GlobalPosition + new Vector2(0, -10), 20f, false, 0.6f, new Color("8f62df"));
            _summons.Add(slime);
        }
        if (!await Wait(0.6f))
            return;
    }

    private int CountSummons()
    {
        _summons.RemoveAll(s => !IsInstanceValid(s) || s is Enemy { IsDead: true });
        return _summons.Count;
    }

    private void OpenWeakSpot()
    {
        if (IsDead)
            return;
        _weakLeft = WeakSpotTime;
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "Its heart is glowing - strike now!");
    }

    private void SpawnSweepDust()
    {
        var dust = new CpuParticles2D
        {
            Amount = 24,
            OneShot = true,
            Explosiveness = 0.9f,
            Lifetime = 0.6,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(BranchReach * 0.5f, 2),
            Position = new Vector2(-BranchReach * 0.5f - 20f, -2),
            Direction = Vector2.Up,
            Spread = 40f,
            InitialVelocityMin = 20f,
            InitialVelocityMax = 70f,
            Gravity = new Vector2(0, 200),
            ScaleAmountMin = 1f,
            ScaleAmountMax = 3f,
            Color = new Color("4a3a33"),
            Emitting = false,
        };
        AddChild(dust);
        dust.Emitting = true;
        GetTree().CreateTimer(1.0).Timeout += dust.QueueFree;
    }

    // ---------- Damage ----------

    private void DealContactDamage()
    {
        foreach (Area2D area in _contact.GetOverlappingAreas())
            if (area is Hurtbox hurtbox && !hurtbox.IsInvulnerable)
                hurtbox.ReceiveHit(_contact);
    }

    private void UpdatePhase()
    {
        if (IsDead)
            return;
        float ratio = (float)_health.Current / Mathf.Max(1, _health.MaxHealth);
        int phase = ratio > 2f / 3f ? 1 : ratio > 1f / 3f ? 2 : 3;
        if (phase <= Phase)
            return;
        Phase = phase;
        EmitSignal(SignalName.PhaseChanged, phase);
        AudioManager.Instance.PlaySfx(RoarSound, false);
        if (_player is Player player)
            player.Shake(5f, 0.7f);
        string text = phase == 2
            ? "The Guardian rages - the forest answers its call!"
            : "Its bark hardens! Dodge, and wait for its heart to glow.";
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, text);
        _cooldown = Mathf.Min(_cooldown, 1.0);
        if (phase == 2)
            _attackCount = 2; // the next attack is a summon: the slimes are the sign that phase 2 started
    }

    private void OnHurt(Hitbox hitbox)
    {
        if (IsDead)
            return;
        MusicDirector.ReportCombatIfAny();
        if (IsArmored)
        {
            AudioManager.Instance.PlaySfx(ArmorSound);
            if (!_armorHinted)
            {
                _armorHinted = true;
                EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, "Your weapon bounces off the hardened bark!");
            }
            return;
        }
        AudioManager.Instance.PlaySfx(HurtSound);
        _flash?.Kill();
        _sprite.Modulate = new Color(1f, 0.45f, 0.45f);
        _flash = CreateTween();
        _flash.TweenProperty(_sprite, "modulate", Colors.White, 0.25);
    }

    private void Die()
    {
        if (IsDead)
            return;
        IsDead = true;
        _busy = true;
        _weakLeft = 0;
        _branch.SetDeferred(Area2D.PropertyName.Monitoring, false);
        _contact.SetDeferred(Area2D.PropertyName.Monitoring, false);
        _hurtbox.SetDeferred(Area2D.PropertyName.Monitorable, false);
        _branchWarning.Visible = false;
        foreach (Node summon in _summons)
            if (IsInstanceValid(summon) && summon is Enemy enemy && !enemy.IsDead)
                enemy.QueueFree();

        AudioManager.Instance.PlaySfx(DeathSound, false);
        if (_player is Player player)
            player.Shake(6f, 1.2f);

        GameState state = GameState.Instance;
        state.StoryFlags.Add(DefeatedFlag);
        state.AddXp(XpReward);
        QuestManager.Instance.ReportProgress(QuestType.Kill, Id);
        EventBus.Instance.EmitSignal(EventBus.SignalName.EnemyKilled, Id, "");
        EventBus.Instance.EmitSignal(EventBus.SignalName.BossDefeated);
        EmitSignal(SignalName.Defeated);
        GiveReward();

        if (_sprite.SpriteFrames.HasAnimation("death"))
        {
            _sprite.Play("death");
            _sprite.AnimationFinished += FadeAway;
        }
        else
        {
            FadeAway();
        }
    }

    private void GiveReward()
    {
        Node level = SceneManager.Instance.CurrentLevel ?? GetTree().CurrentScene;
        if (Reward == null || level == null)
            return;
        // Drops in front of the trunk, where the player stands.
        var pickup = Pickup.Spawn(level, Reward, 1, GlobalPosition + new Vector2(-70, 0), GlobalPosition + HeartOffset, 1.0f);
        pickup.Persistent = false;
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"The Forest Guardian falls! It leaves behind the {Reward.DisplayName}");
    }

    private void FadeAway()
    {
        _heartLight.Visible = false;
        Tween tween = CreateTween();
        tween.TweenProperty(_sprite, "modulate", new Color(0.4f, 0.3f, 0.5f, 0f), 2.0);
        tween.TweenCallback(Callable.From(() =>
        {
            GetNodeOrNull<CollisionShape2D>("Body/CollisionShape2D")?.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            Visible = false;
        }));
    }

    // ---------- Helpers ----------

    private void PlayOnce(StringName animation)
    {
        if (!_sprite.SpriteFrames.HasAnimation(animation))
            return;
        _sprite.Play(animation);
    }

    /// <summary>Connected once in _Ready: one-shot animations (attack) fall back to idle; death stays.</summary>
    private void BackToIdle()
    {
        if (!IsDead && _sprite.Animation != "idle")
            _sprite.Play("idle");
    }

    /// <summary>Waits (game time). False when the guardian died or left the tree meanwhile: stop the attack.</summary>
    private async System.Threading.Tasks.Task<bool> Wait(float seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds, false, true), SceneTreeTimer.SignalName.Timeout);
        return IsInstanceValid(this) && IsInsideTree() && !IsDead;
    }
}
