using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.Levels;
using TheForgottenQuest.Objects;
using TheForgottenQuest.Utils;
using TheForgottenQuest.Vfx;
using TheForgottenQuest.Weapons;

namespace TheForgottenQuest.Actors;

/// <summary>
/// A walking enemy driven by EnemyData: Patrol → Chase (player within DetectRange) → Attack (close
/// enough) → back to Chase; any → Hurt (knockback) → Chase; any → Dead.
/// Touching it hurts (ContactHitbox); the "attack" animation turns AttackHitbox on during
/// Data.AttackHitFrames. It never walks off ledges and never follows the player into a SafeZone.
/// Death gives XP, counts for Kill quests (Data.Id and QuestTag) and may drop Data.Drop.
/// Animations: idle, move, attack, hurt, death. Origin = feet.
///
/// Dark Forest extras (all from EnemyData): stronger at night (Night*), a leap at the player when
/// attacking (LeapVelocity, spiders), poisonous bites (PoisonSeconds), and ranged attacks
/// (ProjectileTexture: shoots on AttackHitFrames.X and backs off to KeepDistance, archers).
/// </summary>
public partial class Enemy : CharacterBody2D
{
    private enum Mode { Patrol, Chase, Attack, Hurt, Dead }

    [Export] public EnemyData Data { get; set; }
    /// <summary>Which way the sprite sheet faces when not flipped.</summary>
    [Export] public bool SpriteFacesRight { get; set; } = true;
    /// <summary>Extra Kill-quest id, e.g. "haunted_house" for the monsters in Tobias' house.</summary>
    [Export] public StringName QuestTag { get; set; } = "";
    /// <summary>Placed by hand and should stay dead after a reload (story flag). Off for spawned enemies.</summary>
    [Export] public bool Persistent { get; set; }
    /// <summary>Walks this far left/right of where it appeared while nobody is around.</summary>
    [Export] public float PatrolDistance { get; set; } = 64f;
    [Export] public Texture2D DeathEffect { get; set; }
    [Export] public float HurtTime { get; set; } = 0.3f;

    public static readonly StringName AnimIdle = "idle";
    public static readonly StringName AnimMove = "move";
    public static readonly StringName AnimAttack = "attack";
    public static readonly StringName AnimHurt = "hurt";
    public static readonly StringName AnimDeath = "death";

    public bool IsDead => _mode == Mode.Dead;

    private AnimatedSprite2D _sprite;
    private HealthComponent _health;
    private Hurtbox _hurtbox;
    private Hitbox _contact;
    private Hitbox _attack;
    private CollisionShape2D _body;
    private float _attackOffsetX;
    private float _gravity;
    private Mode _mode = Mode.Patrol;
    private int _facing = 1;
    private Vector2 _home;
    private double _modeTime;
    private double _attackCooldown;
    private double _pauseLeft;
    private Node2D _player;
    private Tween _flash;
    private float _speed;
    private bool _leaping;
    private double _poisonLeft;
    private double _poisonTick;

    private bool IsRanged => Data.ProjectileTexture != null;
    /// <summary>Spawned by a boss: not counted for drops.</summary>
    public bool NoDrops { get; set; }

    private StringName KilledFlag => $"killed_{GetPath()}";

    public override void _Ready()
    {
        if (Persistent && GameState.Instance.StoryFlags.Contains(KilledFlag))
        {
            QueueFree();
            return;
        }
        AddToGroup(Groups.Enemies);
        _gravity = (float)ProjectSettings.GetSetting("physics/2d/default_gravity");
        _sprite = GetNode<AnimatedSprite2D>("Sprite");
        _health = GetNode<HealthComponent>("HealthComponent");
        _hurtbox = GetNode<Hurtbox>("Hurtbox");
        _contact = GetNode<Hitbox>("ContactHitbox");
        _attack = GetNodeOrNull<Hitbox>("AttackHitbox");
        _body = GetNode<CollisionShape2D>("CollisionShape2D");

        Data ??= new EnemyData();
        // Enemies that appear at night are tougher (and look it: a faint red glow).
        bool night = DayNight.Instance?.IsNight ?? false;
        int damageBonus = night ? Data.NightDamageBonus : 0;
        _speed = Data.MoveSpeed * (night ? Data.NightSpeedMultiplier : 1f);
        _health.Reset(Mathf.Max(1, Mathf.RoundToInt(Data.MaxHealth * (night ? Data.NightHealthMultiplier : 1f))));
        if (night && (Data.NightHealthMultiplier > 1f || Data.NightDamageBonus > 0))
            _sprite.SelfModulate = new Color(1f, 0.8f, 0.85f);
        _health.Died += OnDied;
        _hurtbox.Hurt += OnHurt;
        _contact.Damage = Data.ContactDamage + damageBonus;
        if (_attack != null)
        {
            _attack.Damage = Data.AttackDamage + damageBonus;
            _attack.Monitoring = false;
            _attackOffsetX = _attack.Position.X;
            _attack.HitLanded += PoisonTarget;
        }
        _sprite.AnimationFinished += OnAnimationFinished;
        _sprite.FrameChanged += OnFrameChanged;

        _home = GlobalPosition;
        SetFacing(GD.Randf() < 0.5f ? -1 : 1);
        _attackCooldown = Data.AttackCooldown * GD.Randf();
        Play(AnimIdle);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_mode == Mode.Dead)
        {
            ApplyGravity(delta);
            Velocity = new Vector2(Mathf.MoveToward(Velocity.X, 0, 400 * (float)delta), Velocity.Y);
            MoveAndSlide();
            return;
        }

        _modeTime += delta;
        _attackCooldown -= delta;
        UpdatePoison(delta);
        if (_mode == Mode.Dead)
            return; // the poison finished it
        _player ??= GetTree().GetFirstNodeInGroup(Groups.Player) as Node2D;
        DealContactDamage();
        ApplyGravity(delta);

        switch (_mode)
        {
            case Mode.Patrol:
                Patrol(delta);
                break;
            case Mode.Chase:
                Chase();
                break;
            case Mode.Attack:
                if (_leaping && !IsOnFloor())
                    break; // keep flying at the player
                _leaping = false;
                Velocity = new Vector2(Mathf.MoveToward(Velocity.X, 0, 600 * (float)delta), Velocity.Y);
                break;
            case Mode.Hurt:
                Velocity = new Vector2(Mathf.MoveToward(Velocity.X, 0, 300 * (float)delta), Velocity.Y);
                if (_modeTime >= HurtTime)
                    SetMode(Mode.Chase);
                break;
        }
        MoveAndSlide();
    }

    // ---------- Behaviour ----------

    private void Patrol(double delta)
    {
        if (CanSeePlayer())
        {
            SetMode(Mode.Chase);
            return;
        }
        if (_pauseLeft > 0)
        {
            _pauseLeft -= delta;
            Velocity = new Vector2(0, Velocity.Y);
            Play(AnimIdle);
            return;
        }
        float offset = GlobalPosition.X - _home.X;
        if (offset > PatrolDistance && _facing > 0 || offset < -PatrolDistance && _facing < 0 || Blocked(_facing))
        {
            SetFacing(-_facing);
            _pauseLeft = GD.RandRange(0.6, 1.8);
            return;
        }
        Velocity = new Vector2(_facing * _speed * Data.PatrolSpeedFactor, Velocity.Y);
        Play(AnimMove);
    }

    private void Chase()
    {
        if (_player == null || !CanSeePlayer(1.6f))
        {
            _home = GlobalPosition;
            SetMode(Mode.Patrol);
            return;
        }
        MusicDirector.ReportCombatIfAny();
        float dx = _player.GlobalPosition.X - GlobalPosition.X;
        int dir = dx >= 0 ? 1 : -1;
        SetFacing(dir);

        float dy = Mathf.Abs(_player.GlobalPosition.Y - GlobalPosition.Y);
        bool inRange = Mathf.Abs(dx) <= Data.AttackRange && dy < (IsRanged ? 96 : 32);
        if (inRange && (_attack != null || IsRanged) && _attackCooldown <= 0 && _sprite.SpriteFrames.HasAnimation(AnimAttack))
        {
            SetMode(Mode.Attack);
            return;
        }
        // Archers keep their distance: step back when the player gets close.
        if (IsRanged && Mathf.Abs(dx) < Data.KeepDistance && !Blocked(-dir))
        {
            Velocity = new Vector2(-dir * _speed * 0.8f, Velocity.Y);
            Play(AnimMove);
            return;
        }
        if (IsRanged && inRange)
        {
            Velocity = new Vector2(0, Velocity.Y);
            Play(AnimIdle);
            return;
        }
        // Stand still close to the player, at a ledge, or at the edge of a safe zone.
        if (Mathf.Abs(dx) < 6 || Blocked(dir))
        {
            Velocity = new Vector2(0, Velocity.Y);
            Play(AnimIdle);
            return;
        }
        Velocity = new Vector2(dir * _speed, Velocity.Y);
        Play(AnimMove);
    }

    private bool CanSeePlayer(float rangeMultiplier = 1f)
    {
        if (_player is not Actors.Player { } player || GameState.Instance.Health <= 0 || player.InputLocked)
            return false;
        if (SafeZone.IsSafe(player.GlobalPosition))
            return false;
        Vector2 d = player.GlobalPosition - GlobalPosition;
        return Mathf.Abs(d.X) <= Data.DetectRange * rangeMultiplier && Mathf.Abs(d.Y) <= 64;
    }

    /// <summary>A wall, a drop or a safe zone right ahead in this direction.</summary>
    private bool Blocked(int dir)
    {
        if (IsOnWall() && GetWallNormal().X * dir < 0)
            return true;
        float half = _body.Shape is RectangleShape2D rect ? rect.Size.X * 0.5f : 8f;
        Vector2 ahead = GlobalPosition + new Vector2(dir * (half + 6), 0);
        if (SafeZone.IsSafe(ahead))
            return true;
        if (!IsOnFloor())
            return false;
        var query = PhysicsRayQueryParameters2D.Create(ahead + new Vector2(0, -4), ahead + new Vector2(0, 18), CollisionLayers.World);
        return GetWorld2D().DirectSpaceState.IntersectRay(query).Count == 0;
    }

    private void DealContactDamage()
    {
        foreach (Area2D area in _contact.GetOverlappingAreas())
            if (area is Hurtbox hurtbox && !hurtbox.IsInvulnerable && hurtbox.ReceiveHit(_contact))
                PoisonTarget(hurtbox);
    }

    private void PoisonTarget(Hurtbox hurtbox)
    {
        if (Data.PoisonSeconds > 0 && hurtbox.GetParent() is Actors.Player player)
            player.ApplyPoison(Data.PoisonSeconds);
    }

    // ---------- Poison (Poison Staff) ----------

    /// <summary>Takes 1 damage every second for this long, tinted green.</summary>
    public void ApplyPoison(float seconds)
    {
        if (_mode == Mode.Dead || seconds <= 0)
            return;
        if (_poisonLeft <= 0)
            _poisonTick = 1.0;
        _poisonLeft = Mathf.Max(_poisonLeft, seconds);
    }

    private void UpdatePoison(double delta)
    {
        if (_poisonLeft <= 0)
            return;
        _poisonLeft -= delta;
        _poisonTick -= delta;
        _sprite.Modulate = _poisonLeft > 0 ? new Color(0.65f, 1f, 0.5f) : Colors.White;
        if (_poisonTick > 0)
            return;
        _poisonTick = 1.0;
        _health.TakeDamage(1);
    }

    private void SetMode(Mode mode)
    {
        _mode = mode;
        _modeTime = 0;
        if (_attack != null)
            _attack.SetDeferred(Area2D.PropertyName.Monitoring, false);
        switch (mode)
        {
            case Mode.Attack:
                Velocity = new Vector2(0, Velocity.Y);
                _attackCooldown = Data.AttackCooldown;
                if (Data.LeapVelocity != Vector2.Zero && IsOnFloor())
                {
                    _leaping = true;
                    Velocity = new Vector2(_facing * Data.LeapVelocity.X, -Data.LeapVelocity.Y);
                }
                Play(AnimAttack, true);
                if (!IsRanged)
                    AudioManager.Instance.PlaySfx(Data.AttackSound);
                break;
            case Mode.Hurt:
                Play(_sprite.SpriteFrames.HasAnimation(AnimHurt) ? AnimHurt : AnimIdle, true);
                break;
        }
    }

    // ---------- Damage ----------

    private void OnHurt(Hitbox hitbox)
    {
        if (_mode == Mode.Dead)
            return;
        float dir = Mathf.Sign(GlobalPosition.X - hitbox.GlobalPosition.X);
        if (dir == 0)
            dir = -_facing;
        Velocity = new Vector2(dir * hitbox.Knockback * Data.KnockbackTaken, -60f * Data.KnockbackTaken);
        SetFacing(-(int)dir);
        Flash();
        AudioManager.Instance.PlaySfx(Data.HurtSound);
        MusicDirector.ReportCombatIfAny();
        if (!_health.IsDead)
            SetMode(Mode.Hurt);
    }

    private void OnDied()
    {
        _mode = Mode.Dead;
        _contact.SetDeferred(Area2D.PropertyName.Monitoring, false);
        _hurtbox.SetDeferred(Area2D.PropertyName.Monitorable, false);
        _attack?.SetDeferred(Area2D.PropertyName.Monitoring, false);
        RemoveFromGroup(Groups.Enemies);
        AudioManager.Instance.PlaySfx(Data.DeathSound);
        if (_sprite.SpriteFrames.HasAnimation(AnimDeath))
            Play(AnimDeath, true);
        else
            Callable.From(Vanish).CallDeferred(); // no death animation: just poof

        GameState state = GameState.Instance;
        if (Persistent)
            state.StoryFlags.Add(KilledFlag);
        state.AddXp(Data.XpReward);
        QuestManager.Instance.ReportProgress(QuestType.Kill, Data.Id);
        QuestManager.Instance.ReportProgress(QuestType.Kill, QuestTag);
        EventBus.Instance.EmitSignal(EventBus.SignalName.EnemyKilled, Data.Id, QuestTag);
        DropLoot();
    }

    private void DropLoot()
    {
        if (NoDrops || GetParent() == null)
            return;
        DropOne(Data.Drop, Data.DropChance, Data.DropAmount);
        DropOne(Data.ExtraDrop, Data.ExtraDropChance, Data.ExtraDropAmount);
    }

    private void DropOne(ItemData item, float chance, Vector2I amount)
    {
        if (item == null || GD.Randf() > chance)
            return;
        int count = GD.RandRange(amount.X, Mathf.Max(amount.X, amount.Y));
        Node parent = SceneManager.Instance.CurrentLevel ?? GetParent();
        Pickup.Spawn(parent, item, count, GlobalPosition + new Vector2((float)GD.RandRange(-14, 14), 0),
            GlobalPosition + new Vector2(0, -16));
    }

    private void Vanish()
    {
        OneShotEffect.Spawn(this, DeathEffect, GlobalPosition + new Vector2(0, -12), 20f, false, 0.6f);
        Tween tween = CreateTween();
        tween.TweenProperty(_sprite, "modulate:a", 0f, 0.3);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    private void Flash()
    {
        _flash?.Kill();
        _sprite.Modulate = new Color(1f, 0.35f, 0.35f);
        _flash = CreateTween();
        _flash.TweenProperty(_sprite, "modulate", Colors.White, 0.25);
    }

    // ---------- Animation ----------

    private void OnFrameChanged()
    {
        if (_mode != Mode.Attack || _sprite.Animation != AnimAttack)
            return;
        int frame = _sprite.Frame;
        if (IsRanged && frame == Data.AttackHitFrames.X)
            Shoot();
        if (_attack == null)
            return;
        _attack.SetDeferred(Area2D.PropertyName.Monitoring, frame >= Data.AttackHitFrames.X && frame <= Data.AttackHitFrames.Y);
    }

    private void Shoot()
    {
        if (_player == null)
            return;
        bool night = DayNight.Instance?.IsNight ?? false;
        Vector2 from = GlobalPosition + new Vector2(_facing * 14, -30);
        EnemyProjectile.Fire(this, Data.ProjectileTexture, Data.ProjectileTextureAngle, from,
            _player.GlobalPosition + new Vector2(0, -24), Data.ProjectileSpeed, Data.ProjectileGravity,
            Data.AttackDamage + (night ? Data.NightDamageBonus : 0), Data.PoisonSeconds);
        AudioManager.Instance.PlaySfx(Data.AttackSound);
    }

    private void OnAnimationFinished()
    {
        if (_mode == Mode.Dead)
            Vanish();
        else if (_mode == Mode.Attack)
            SetMode(Mode.Chase);
    }

    private void Play(StringName animation, bool restart = false)
    {
        if (!_sprite.SpriteFrames.HasAnimation(animation))
            animation = AnimIdle;
        if (restart || _sprite.Animation != animation)
            _sprite.Play(animation);
        if (restart)
            _sprite.Frame = 0;
    }

    private void SetFacing(int dir)
    {
        _facing = dir;
        _sprite.FlipH = (dir < 0) == SpriteFacesRight;
        if (_attack != null)
            _attack.Position = new Vector2(_attackOffsetX * dir, _attack.Position.Y);
    }

    private void ApplyGravity(double delta)
    {
        if (!IsOnFloor())
            Velocity = new Vector2(Velocity.X, Mathf.Min(Velocity.Y + _gravity * (float)delta, 420f));
    }
}
