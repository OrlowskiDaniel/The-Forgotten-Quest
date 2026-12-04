using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A tree that can be cut down with an axe. Every chop shakes it and sheds leaves; after Hits chops it
/// falls over, drops planks (and fruit for apple trees) that the player picks up by walking over them,
/// and leaves a stump. It grows back the next morning (DayNight). Other weapons just bounce off.
/// The hurtbox is on the enemy_hurtbox layer, so the player's normal attack hitbox finds it.
/// </summary>
public partial class ChoppableTree : Node2D
{
    [Export] public Texture2D TreeTexture { get; set; }
    /// <summary>Where the texture's ground point is: the sprite is drawn at -offset from the node (feet).</summary>
    [Export] public Vector2 TextureOffset { get; set; } = new(-64, -124);
    /// <summary>Chops it takes to fell the tree.</summary>
    [Export] public int Hits { get; set; } = 4;
    [Export] public ToolKind RequiredTool { get; set; } = ToolKind.Axe;

    [ExportGroup("Drops")]
    [Export] public ItemData Planks { get; set; }
    /// <summary>Random amount of planks, min..max (inclusive).</summary>
    [Export] public Vector2I PlankAmount { get; set; } = new(2, 4);
    /// <summary>Apples for apple trees; leave empty for other trees.</summary>
    [Export] public ItemData Fruit { get; set; }
    [Export] public Vector2I FruitAmount { get; set; } = new(1, 3);
    [Export] public int XpReward { get; set; } = 3;
    /// <summary>Drops land within this many pixels left/right of the trunk.</summary>
    [Export] public float DropSpread { get; set; } = 28f;

    [ExportGroup("Effects")]
    [Export] public AudioStream FallSound { get; set; }
    [Export] public AudioStream WrongToolSound { get; set; }
    [Export] public Color LeafColor { get; set; } = new(0.35f, 0.62f, 0.25f);
    [Export] public float ShakeDegrees { get; set; } = 3f;
    /// <summary>Height above the feet where the leaves come from.</summary>
    [Export] public float CanopyHeight { get; set; } = 80f;

    /// <summary>Saved in GameState.FelledTrees. Defaults to the node path inside the level.</summary>
    [Export] public StringName TreeId { get; set; } = "";

    private static double _lastWrongToolHint = -100;

    private Sprite2D _sprite;
    private Sprite2D _stump;
    private Hurtbox _hurtbox;
    private HealthComponent _health;
    private CpuParticles2D _leaves;
    private Tween _shake;
    private bool _felled;

    public override void _Ready()
    {
        if (string.IsNullOrEmpty(TreeId))
            TreeId = $"{Owner?.SceneFilePath}:{Owner?.GetPathTo(this)}";

        _sprite = GetNode<Sprite2D>("Sprite");
        _stump = GetNode<Sprite2D>("Stump");
        _hurtbox = GetNode<Hurtbox>("Hurtbox");
        _health = GetNode<HealthComponent>("HealthComponent");
        if (TreeTexture != null)
            _sprite.Texture = TreeTexture;
        _sprite.Offset = TextureOffset;
        _leaves = MakeLeaves();
        AddChild(_leaves);

        _health.Reset(Hits);
        _hurtbox.DamageModifier = ChopDamage;
        _hurtbox.Hurt += OnChopped;
        _health.Died += Fell;
        EventBus.Instance.DayStarted += OnDayStarted;

        GameState state = GameState.Instance;
        if (state.FelledTrees.TryGetValue(TreeId, out int day))
        {
            if (day < state.Day)
                state.FelledTrees.Remove(TreeId); // a night has passed: grown back
            else
                ShowFelled();
        }
    }

    public override void _ExitTree() => EventBus.Instance.DayStarted -= OnDayStarted;

    private int ChopDamage(int damage)
    {
        if (GameState.Instance.CurrentWeapon is ToolData tool && tool.Kind == RequiredTool)
            return 1;
        // Wrong tool: show a hint now and then.
        double now = Time.GetTicksMsec() / 1000.0;
        if (now - _lastWrongToolHint > 4)
        {
            _lastWrongToolHint = now;
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"You need an {RequiredTool.ToString().ToLower()} to chop trees");
        }
        AudioManager.Instance.PlaySfx(WrongToolSound);
        return 0;
    }

    private void OnChopped(Hitbox hitbox)
    {
        if (_felled)
            return;
        // Lean away from the hit, then wobble back.
        float away = Mathf.Sign(GlobalPosition.X - hitbox.GlobalPosition.X);
        if (away == 0)
            away = 1;
        _shake?.Kill();
        _shake = CreateTween();
        _shake.TweenProperty(_sprite, "rotation_degrees", ShakeDegrees * away, 0.05);
        _shake.TweenProperty(_sprite, "rotation_degrees", -ShakeDegrees * 0.5f * away, 0.08);
        _shake.TweenProperty(_sprite, "rotation_degrees", 0f, 0.1);
        _leaves.Restart();
    }

    private void Fell()
    {
        if (_felled)
            return;
        _felled = true;
        GameState state = GameState.Instance;
        state.FelledTrees[TreeId] = state.Day;
        _hurtbox.SetDeferred(Area2D.PropertyName.Monitorable, false);

        AudioManager.Instance.PlaySfx(FallSound);
        _leaves.Amount = 24;
        _leaves.Restart();

        // Topple away from the player and fade.
        float away = 1f;
        if (GetTree().GetFirstNodeInGroup(Utils.Groups.Player) is Node2D player)
            away = GlobalPosition.X >= player.GlobalPosition.X ? 1f : -1f;
        _shake?.Kill();
        _stump.Visible = true;
        Tween fall = CreateTween();
        fall.TweenProperty(_sprite, "rotation_degrees", 85f * away, 0.7).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        fall.TweenProperty(_sprite, "modulate:a", 0f, 0.3);
        fall.TweenCallback(Callable.From(() => _sprite.Visible = false));

        // Deferred: this runs inside a physics callback (the hit), where new areas can't be added.
        Callable.From(() => SpawnDrops(away)).CallDeferred();
        state.AddXp(XpReward);
    }

    private void SpawnDrops(float away)
    {
        Node parent = Owner ?? GetParent(); // the level root, so drops draw in front of the props
        Vector2 popFrom = GlobalPosition + new Vector2(0, -24);
        if (Planks != null)
        {
            int planks = GD.RandRange(PlankAmount.X, PlankAmount.Y);
            // Planks in two or three piles so they visibly scatter.
            int piles = Mathf.Min(planks, 3);
            for (int i = 0; i < piles; i++)
            {
                int count = planks / piles + (i < planks % piles ? 1 : 0);
                Vector2 landAt = GlobalPosition + new Vector2(away * (8 + i * DropSpread / piles) + (float)GD.RandRange(-4.0, 4.0), 0);
                Pickup.Spawn(parent, Planks, count, landAt, popFrom);
            }
        }
        if (Fruit != null)
        {
            int fruit = GD.RandRange(FruitAmount.X, FruitAmount.Y);
            for (int i = 0; i < fruit; i++)
            {
                Vector2 landAt = GlobalPosition + new Vector2((float)GD.RandRange(-DropSpread, DropSpread), 0);
                Pickup.Spawn(parent, Fruit, 1, landAt, GlobalPosition + new Vector2((float)GD.RandRange(-16.0, 16.0), -CanopyHeight * 0.7f));
            }
        }
    }

    private void ShowFelled()
    {
        _felled = true;
        _sprite.Visible = false;
        _stump.Visible = true;
        _hurtbox.SetDeferred(Area2D.PropertyName.Monitorable, false);
    }

    private void OnDayStarted(int day)
    {
        if (!_felled)
            return;
        GameState.Instance.FelledTrees.Remove(TreeId);
        _felled = false;
        _health.Reset(Hits);
        _hurtbox.SetDeferred(Area2D.PropertyName.Monitorable, true);

        // Grow back: from a sapling-sized scale up to full size.
        _sprite.Visible = true;
        _sprite.RotationDegrees = 0;
        _sprite.Modulate = Colors.White;
        _sprite.Scale = new Vector2(0.2f, 0.2f);
        Tween grow = CreateTween();
        grow.TweenProperty(_sprite, "scale", Vector2.One, 1.2).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        grow.TweenCallback(Callable.From(() => _stump.Visible = false));
    }

    private CpuParticles2D MakeLeaves()
    {
        return new CpuParticles2D
        {
            Emitting = false,
            OneShot = true,
            Amount = 10,
            Lifetime = 0.9,
            Explosiveness = 0.9f,
            Position = new Vector2(0, -CanopyHeight),
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(28, 18),
            Direction = Vector2.Down,
            Spread = 60f,
            Gravity = new Vector2(0, 160),
            InitialVelocityMin = 10f,
            InitialVelocityMax = 50f,
            AngularVelocityMin = -180f,
            AngularVelocityMax = 180f,
            ScaleAmountMin = 1.5f,
            ScaleAmountMax = 2.5f,
            Color = LeafColor,
            ZIndex = 2,
        };
    }
}
