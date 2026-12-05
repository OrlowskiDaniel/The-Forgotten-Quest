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
/// A walking enemy driven by EnemyData: Patrol → Chase (player within DetectRange) → Attack (close
/// enough) → back to Chase; any → Hurt (knockback) → Chase; any → Dead.
/// Touching it hurts (ContactHitbox); the "attack" animation turns AttackHitbox on during
/// Data.AttackHitFrames. It never walks off ledges and never follows the player into a SafeZone.
/// Death gives XP, counts for Kill quests (Data.Id and QuestTag) and may drop Data.Drop.
/// Animations: idle, move, attack, hurt, death. Origin = feet.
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
        _health.Reset(Data.MaxHealth);
        _health.Died += OnDied;
        _hurtbox.Hurt += OnHurt;
        _contact.Damage = Data.ContactDamage;
        if (_attack != null)
        {
            _attack.Damage = Data.AttackDamage;
            _attack.Monitoring = false;
            _attackOffsetX = _attack.Position.X;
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
        Velocity = new Vector2(_facing * Data.MoveSpeed * Data.PatrolSpeedFactor, Velocity.Y);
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

        bool inRange = Mathf.Abs(dx) <= Data.AttackRange && Mathf.Abs(_player.GlobalPosition.Y - GlobalPosition.Y) < 32;
        if (inRange && _attack != null && _attackCooldown <= 0 && _sprite.SpriteFrames.HasAnimation(AnimAttack))
        {
            SetMode(Mode.Attack);
            return;
        }
        // Stand still close to the player, at a ledge, or at the edge of a safe zone.
        if (Mathf.Abs(dx) < 6 || Blocked(dir))
        {
            Velocity = new Vector2(0, Velocity.Y);
            Play(AnimIdle);
            return;
        }
        Velocity = new Vector2(dir * Data.MoveSpeed, Velocity.Y);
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
            if (area is Hurtbox hurtbox && !hurtbox.IsInvulnerable)
                hurtbox.ReceiveHit(_contact);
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
                Play(AnimAttack, true);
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
        Play(_sprite.SpriteFrames.HasAnimation(AnimDeath) ? AnimDeath : AnimHurt, true);
        AudioManager.Instance.PlaySfx(Data.DeathSound);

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
        if (Data.Drop == null || GD.Randf() > Data.DropChance || GetParent() == null)
            return;
        int count = GD.RandRange(Data.DropAmount.X, Mathf.Max(Data.DropAmount.X, Data.DropAmount.Y));
        Node parent = SceneManager.Instance.CurrentLevel ?? GetParent();
        Pickup.Spawn(parent, Data.Drop, count, GlobalPosition + new Vector2((float)GD.RandRange(-14, 14), 0),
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
        if (_mode != Mode.Attack || _attack == null || _sprite.Animation != AnimAttack)
            return;
        int frame = _sprite.Frame;
        _attack.SetDeferred(Area2D.PropertyName.Monitoring, frame >= Data.AttackHitFrames.X && frame <= Data.AttackHitFrames.Y);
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
