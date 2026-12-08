using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Actors;

/// <summary>
/// The Forest Guardian's arena. When the player walks past the entrance, walls of thorny roots shut
/// behind them, the boss wakes up, boss music plays and a health bar appears at the top of the screen.
/// When the boss falls the walls sink and the bar fades. Already defeated (story flag): nothing happens.
/// Area2D, mask: player. Its CollisionShape2D is the trigger; LeftX / RightX are where the walls rise.
/// </summary>
public partial class BossArena : Area2D
{
    [Export] public ForestGuardian Boss { get; set; }
    /// <summary>Global x of the wall that closes behind the player, and of the one in front.</summary>
    [Export] public float LeftX { get; set; }
    [Export] public float RightX { get; set; }
    /// <summary>Global y of the arena floor.</summary>
    [Export] public float FloorY { get; set; }
    [Export] public float WallHeight { get; set; } = 160f;
    [Export] public Texture2D WallTexture { get; set; }
    [Export] public AudioStream BossMusic { get; set; }
    [Export] public AudioStream VictoryMusic { get; set; }
    [Export] public AudioStream WallSound { get; set; }

    private StaticBody2D _left;
    private StaticBody2D _right;
    private CanvasLayer _ui;
    private ColorRect _bar;
    private ColorRect _barBack;
    private Label _name;
    private bool _started;
    private AudioStream _levelMusic;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = CollisionLayers.Player;
        Monitorable = false;
        if (Boss == null || !IsInstanceValid(Boss) || GameState.Instance.StoryFlags.Contains(Boss.DefeatedFlag))
            return;
        Boss.ArenaSpan = new Vector2(LeftX, RightX);
        _left = MakeWall(LeftX);
        _right = MakeWall(RightX);
        BodyEntered += OnBodyEntered;
        Boss.HealthChanged += (current, max) => UpdateBar(current, max);
        Boss.Defeated += OnBossDefeated;
    }

    private StaticBody2D MakeWall(float x)
    {
        var wall = new StaticBody2D { CollisionLayer = CollisionLayers.World, CollisionMask = 0, Visible = false, ZIndex = -1 }; // behind the ground, so sunk thorns are hidden
        var shape = new CollisionShape2D
        {
            Position = new Vector2(0, -WallHeight * 0.5f),
            Shape = new RectangleShape2D { Size = new Vector2(20, WallHeight) },
            Disabled = true,
        };
        wall.AddChild(shape);
        if (WallTexture != null)
        {
            // Stack the thorn texture up the wall.
            int count = Mathf.CeilToInt(WallHeight / WallTexture.GetHeight());
            for (int i = 0; i < count; i++)
            {
                wall.AddChild(new Sprite2D
                {
                    Texture = WallTexture,
                    Position = new Vector2(0, -WallTexture.GetHeight() * (i + 0.5f)),
                    FlipH = i % 2 == 1,
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                });
            }
        }
        GetParent().CallDeferred(Node.MethodName.AddChild, wall);
        wall.Position = new Vector2(x, FloorY);
        return wall;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_started || body is not Player || Boss == null || Boss.IsDead)
            return;
        _started = true;
        SetWalls(true);
        BuildBar();
        _levelMusic = AudioManager.Instance.CurrentMusic;
        if (MusicDirector() is { } director)
            director.ProcessMode = ProcessModeEnum.Disabled; // the boss track wins
        AudioManager.Instance.PlayMusic(BossMusic, 0.8f);
        EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, Boss.DisplayName + " awakens!");
        Boss.Activate();
        SaveManager.Instance?.RequestSave();
    }

    private Node MusicDirector() => GetTree().CurrentScene?.FindChild(nameof(Levels.MusicDirector), true, false)
        ?? SceneManager.Instance.CurrentLevel?.FindChild(nameof(Levels.MusicDirector), true, false);

    private void OnBossDefeated()
    {
        SetWalls(false);
        if (VictoryMusic != null)
            AudioManager.Instance.PlayMusic(VictoryMusic, 1.5f);
        GetTree().CreateTimer(6.0).Timeout += () =>
        {
            if (!IsInstanceValid(this))
                return;
            if (MusicDirector() is { } director)
                director.ProcessMode = ProcessModeEnum.Inherit;
            else if (_levelMusic != null)
                AudioManager.Instance.PlayMusic(_levelMusic, 2f);
        };
        if (_ui != null)
        {
            Tween tween = CreateTween();
            tween.TweenInterval(1.5);
            tween.TweenProperty(_barBack, "modulate:a", 0f, 1.0);
            tween.TweenCallback(Callable.From(_ui.QueueFree));
        }
        SaveManager.Instance?.RequestSave();
    }

    private void SetWalls(bool closed)
    {
        AudioManager.Instance.PlaySfx(WallSound);
        foreach (StaticBody2D wall in new[] { _left, _right })
        {
            wall.GetChild<CollisionShape2D>(0).SetDeferred(CollisionShape2D.PropertyName.Disabled, !closed);
            wall.Visible = true;
            // The thorns grow out of the ground when closing and sink back into it when opening.
            foreach (Node child in wall.GetChildren())
            {
                if (child is not Sprite2D sprite)
                    continue;
                if (!sprite.HasMeta("base_y"))
                    sprite.SetMeta("base_y", sprite.Position.Y);
                float baseY = (float)sprite.GetMeta("base_y");
                sprite.Position = new Vector2(sprite.Position.X, closed ? baseY + WallHeight : baseY);
                CreateTween().TweenProperty(sprite, "position:y", closed ? baseY : baseY + WallHeight, 0.6)
                    .SetTrans(Tween.TransitionType.Quad);
            }
            if (!closed)
                GetTree().CreateTimer(0.7).Timeout += () => { if (IsInstanceValid(wall)) wall.Visible = false; };
        }
    }

    // ---------- Boss health bar ----------

    private void BuildBar()
    {
        _ui = new CanvasLayer { Layer = 5 };
        AddChild(_ui);
        _barBack = new ColorRect
        {
            Position = new Vector2(170, 14),
            Size = new Vector2(300, 12),
            Color = new Color(0.05f, 0.03f, 0.08f, 0.85f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _ui.AddChild(_barBack);
        _bar = new ColorRect
        {
            Position = new Vector2(2, 2),
            Size = new Vector2(296, 8),
            Color = new Color("8f62df"),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _barBack.AddChild(_bar);
        _name = new Label
        {
            Text = Boss.DisplayName,
            Position = new Vector2(0, -2),
            Size = new Vector2(300, 12),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _name.AddThemeColorOverride("font_outline_color", Colors.Black);
        _name.AddThemeConstantOverride("outline_size", 3);
        _barBack.AddChild(_name);
        _name.Position = new Vector2(0, 12);
        UpdateBar(Boss.Health.Current, Boss.Health.MaxHealth);
    }

    private void UpdateBar(int current, int max)
    {
        if (_bar == null)
            return;
        float ratio = Mathf.Clamp((float)current / Mathf.Max(1, max), 0, 1);
        CreateTween().TweenProperty(_bar, "size:x", 296f * ratio, 0.2);
        _bar.Color = Boss.Phase switch { 1 => new Color("8f62df"), 2 => new Color("c94fbf"), _ => new Color("e83b3b") };
    }
}
