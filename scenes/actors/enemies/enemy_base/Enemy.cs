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
///
/// Jumping: a step or ledge up to Data.JumpHeight high in its way is jumped onto while chasing, and
/// while patrolling when it ended up lower than where it appeared (knocked or chased into a dip), or
/// now and then anyway, so no enemy stays trapped in a pit it could climb out of.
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
    private bool _jumping;
    private double _jumpCooldown;
    private float _spawnY;
    /// <summary>Time spent pushing forward without moving (stuck on a corner the wall check missed).</summary>
    private double _stuckTime;
    private double _poisonLeft;
    private double _poisonTick;
    // Elements from the player's weapon: burning (fire) and chilled (frost).
    private const double BurnTickTime = 0.6;
    private double _burnLeft;
    private double _burnTick;
    private int _burnDamage;
    private AudioStream _burnSound;
    private AnimatedSprite2D _burnFx;
    private double _freezeLeft;
    private float _freezeFactor = 1f;
    private AnimatedSprite2D _freezeFx;
    private bool _tinted;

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
        _spawnY = GlobalPosition.Y;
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
        _attackCooldown -= delta * StatusSpeed;
        UpdatePoison(delta);
        UpdateElements(delta);
        if (_mode == Mode.Dead)
            return; // the poison or the flames finished it
        _player ??= GetTree().GetFirstNodeInGroup(Groups.Player) as Node2D;
        DealContactDamage();
        ApplyGravity(delta);
        _jumpCooldown -= delta;
        if (_jumping && IsOnFloor() && Velocity.Y >= 0)
            _jumping = false;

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
        float wantedX = Velocity.X;
        Vector2 before = GlobalPosition;
        MoveAndSlide();
        TrackStuck(delta, wantedX, before);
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
        if (_jumping)
        {
            Velocity = new Vector2(_facing * _speed * StatusSpeed * Data.PatrolSpeedFactor, Velocity.Y);
            return; // mid-air: keep going over the step
        }
        float offset = GlobalPosition.X - _home.X;
        bool belowSpawn = GlobalPosition.Y > _spawnY + 8f;
        if (Blocked(_facing) && (belowSpawn || GD.Randf() < 0.35f) && TryJumpUp(_facing, Data.PatrolSpeedFactor))
            return;
        if (offset > PatrolDistance && _facing > 0 || offset < -PatrolDistance && _facing < 0 || Blocked(_facing))
        {
            SetFacing(-_facing);
            _pauseLeft = GD.RandRange(0.6, 1.8);
            return;
        }
        Velocity = new Vector2(_facing * _speed * StatusSpeed * Data.PatrolSpeedFactor, Velocity.Y);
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
            Velocity = new Vector2(-dir * _speed * StatusSpeed * 0.8f, Velocity.Y);
            Play(AnimMove);
            return;
        }
        if (IsRanged && inRange)
        {
            Velocity = new Vector2(0, Velocity.Y);
            Play(AnimIdle);
            return;
        }
        // Mid-jump: keep pushing forward so it lands on top of the step.
        if (_jumping)
        {
            Velocity = new Vector2(dir * _speed * StatusSpeed, Velocity.Y);
            return;
        }
        // A step or ledge in the way: jump onto it.
        if (Mathf.Abs(dx) >= 6 && (Blocked(dir) || _stuckTime > 0.35) && TryJumpUp(dir))
            return;
        // Stand still close to the player, at a ledge, or at the edge of a safe zone.
        if (Mathf.Abs(dx) < 6 || Blocked(dir))
        {
            Velocity = new Vector2(0, Velocity.Y);
            Play(AnimIdle);
            return;
        }
        Velocity = new Vector2(dir * _speed * StatusSpeed, Velocity.Y);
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

    /// <summary>
    /// Jumps onto the step ahead if there is one it can reach: something solid at its feet in this
    /// direction, and free space above it within Data.JumpHeight. The jump is just high enough.
    /// </summary>
    private bool TryJumpUp(int dir, float speedFactor = 1f)
    {
        if (Data.JumpHeight <= 0 || !IsOnFloor() || _jumpCooldown > 0 || StatusSpeed < 0.5f)
            return false;
        float half = _body.Shape is RectangleShape2D rect ? rect.Size.X * 0.5f : 8f;
        float reach = half + 8f;
        Vector2 feet = GlobalPosition;
        if (SafeZone.IsSafe(feet + new Vector2(dir * reach, -Data.JumpHeight * 0.5f)))
            return false; // never hop into a safe zone
        PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;

        // Is there a step at all? (Something solid just ahead, a little above the feet.)
        var low = PhysicsRayQueryParameters2D.Create(feet + new Vector2(0, -3), feet + new Vector2(dir * reach, -3), CollisionLayers.World);
        low.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        if (space.IntersectRay(low).Count == 0)
            return false;

        // Too tall? (Still solid ahead at the highest point of the jump.)
        float top = Data.JumpHeight;
        var high = PhysicsRayQueryParameters2D.Create(feet + new Vector2(0, -top), feet + new Vector2(dir * reach, -top), CollisionLayers.World);
        high.Exclude = low.Exclude;
        if (space.IntersectRay(high).Count > 0)
            return false;

        // How high is it? (Look down onto the step from above.)
        float stepX = feet.X + dir * reach;
        var down = PhysicsRayQueryParameters2D.Create(new Vector2(stepX, feet.Y - top), new Vector2(stepX, feet.Y - 1), CollisionLayers.World);
        down.Exclude = low.Exclude;
        var hit = space.IntersectRay(down);
        float height = hit.Count > 0 ? feet.Y - ((Vector2)hit["position"]).Y : top;

        float jumpSpeed = Mathf.Sqrt(2f * _gravity * (height + 10f));
        Velocity = new Vector2(dir * _speed * StatusSpeed * speedFactor, -jumpSpeed);
        _jumping = true;
        _jumpCooldown = 0.6;
        _stuckTime = 0;
        Play(AnimMove);
        return true;
    }

    /// <summary>Counts how long it has been trying to walk without getting anywhere.</summary>
    private void TrackStuck(double delta, float wantedX, Vector2 before)
    {
        bool trying = (_mode == Mode.Chase || _mode == Mode.Patrol) && Mathf.Abs(wantedX) > 1f && IsOnFloor();
        if (trying && Mathf.Abs(GlobalPosition.X - before.X) < Mathf.Abs(wantedX) * (float)delta * 0.25f)
            _stuckTime += delta;
        else
            _stuckTime = 0;
    }

    private void DealContactDamage()
    {
        foreach (Area2D area in _contact.GetOverlappingAreas())
            if (area is Hurtbox hurtbox && !hurtbox.IsInvulnerable && hurtbox.ReceiveHit(_contact))
                PoisonTarget(hurtbox);
    }

    private void PoisonTarget(Hurtbox hurtbox)
    {
        if (Data.PoisonSeconds > 0 && !hurtbox.LastHitBlocked && hurtbox.GetParent() is Actors.Player player)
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
        if (_poisonTick > 0)
            return;
        _poisonTick = 1.0;
        _health.TakeDamage(1);
    }

    // ---------- Elements (merchant weapons) ----------

    /// <summary>Sets it on fire: damage every BurnTickTime for this long, flames drawn at its feet.</summary>
    public void ApplyBurn(float seconds, int damagePerTick, Texture2D flames, int frames, AudioStream tickSound)
    {
        if (_mode == Mode.Dead || seconds <= 0)
            return;
        if (_burnLeft <= 0)
            _burnTick = BurnTickTime;
        _burnLeft = Mathf.Max(_burnLeft, seconds);
        _burnDamage = Mathf.Max(1, damagePerTick);
        _burnSound = tickSound;
        // Fire melts ice.
        _freezeLeft = 0;
        _burnFx = ShowStatus(_burnFx, flames, frames, 0.7f, 0.7f);
        HideStatus(ref _freezeFx);
    }

    /// <summary>Chills it: moves, attacks and animates at speedFactor (0.4 = 40 %) for this long.</summary>
    public void ApplyFreeze(float seconds, float speedFactor, Texture2D crystals, int frames)
    {
        if (_mode == Mode.Dead || seconds <= 0)
            return;
        _freezeLeft = Mathf.Max(_freezeLeft, seconds);
        _freezeFactor = Mathf.Clamp(speedFactor, 0.1f, 1f);
        // Ice puts the fire out.
        _burnLeft = 0;
        HideStatus(ref _burnFx);
        _freezeFx = ShowStatus(_freezeFx, crystals, frames, 1f, 1f);
    }

    /// <summary>Damage that comes from an effect, not a hitbox (chain lightning): flash + knock-free.</summary>
    public void TakeElementDamage(int damage)
    {
        if (_mode == Mode.Dead || damage <= 0)
            return;
        Flash();
        AudioManager.Instance.PlaySfx(Data.HurtSound);
        _health.TakeDamage(damage);
    }

    /// <summary>Speed factor from statuses (chilled enemies are slow).</summary>
    private float StatusSpeed => _freezeLeft > 0 ? _freezeFactor : 1f;

    private void UpdateElements(double delta)
    {
        if (_freezeLeft > 0)
        {
            _freezeLeft -= delta;
            if (_freezeLeft <= 0)
                HideStatus(ref _freezeFx);
        }
        _sprite.SpeedScale = StatusSpeed;

        if (_burnLeft > 0)
        {
            _burnLeft -= delta;
            _burnTick -= delta;
            if (_burnTick <= 0)
            {
                _burnTick = BurnTickTime;
                AudioManager.Instance.PlaySfx(_burnSound);
                _health.TakeDamage(_burnDamage);
            }
            if (_burnLeft <= 0)
                HideStatus(ref _burnFx);
        }
        UpdateStatusTint();
    }

    /// <summary>One tint for every status: frozen blue, burning orange flicker, poisoned green.</summary>
    private void UpdateStatusTint()
    {
        bool any = _freezeLeft > 0 || _burnLeft > 0 || _poisonLeft > 0;
        if (!any && !_tinted || _flash != null && _flash.IsRunning())
            return;
        _tinted = any;
        if (_freezeLeft > 0)
            _sprite.Modulate = new Color(0.6f, 0.85f, 1.25f);
        else if (_burnLeft > 0)
        {
            float flicker = 0.5f + 0.5f * Mathf.Sin((float)Time.GetTicksMsec() / 60f);
            _sprite.Modulate = new Color(1.3f, 0.75f + 0.15f * flicker, 0.5f);
        }
        else if (_poisonLeft > 0)
            _sprite.Modulate = new Color(0.65f, 1f, 0.5f);
        else
            _sprite.Modulate = Colors.White;
    }

    /// <summary>A looping status strip standing at the feet (reused if already shown).</summary>
    private AnimatedSprite2D ShowStatus(AnimatedSprite2D current, Texture2D strip, int frames, float alpha, float scale)
    {
        if (strip == null)
            return current;
        if (IsInstanceValid(current))
            return current;
        var fx = new AnimatedSprite2D
        {
            SpriteFrames = OneShotEffect.FramesFor(strip, 12f, frames, true),
            TextureFilter = TextureFilterEnum.Nearest,
            Centered = false,
            Modulate = new Color(1, 1, 1, alpha),
            Scale = Vector2.One * scale,
            ZIndex = 1,
        };
        // Feet-anchored: the strip's bottom ~20 % sits under the ground line, like the PixelLab pivot.
        fx.Position = new Vector2(-strip.GetWidth() / (float)Mathf.Max(1, frames) / 2f, -strip.GetHeight() * 0.82f) * scale;
        AddChild(fx);
        fx.Play("play");
        return fx;
    }

    private static void HideStatus(ref AnimatedSprite2D fx)
    {
        if (IsInstanceValid(fx))
        {
            AnimatedSprite2D dying = fx;
            Tween fade = dying.CreateTween();
            fade.TweenProperty(dying, "modulate:a", 0f, 0.25);
            fade.TweenCallback(Callable.From(dying.QueueFree));
        }
        fx = null;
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
        _burnLeft = _freezeLeft = _poisonLeft = 0;
        HideStatus(ref _burnFx);
        HideStatus(ref _freezeFx);
        _sprite.SpeedScale = 1f;
        _sprite.Modulate = Colors.White;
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
