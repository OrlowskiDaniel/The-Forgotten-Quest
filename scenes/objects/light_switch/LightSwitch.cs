using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.UI;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A torch or magical lantern the player lights with interact. Once lit it stays lit (story flag),
/// shines a PointLight2D and, with ActivateId set, counts for Activate quests
/// ("A Light in the Darkness": ActivateId = magic_lantern). Origin = bottom centre.
/// Builds its sprite, light, prompt and interact area in code.
/// </summary>
[GlobalClass]
public partial class LightSwitch : Interactable
{
    [Export] public Texture2D UnlitTexture { get; set; }
    [Export] public Texture2D LitTexture { get; set; }
    [Export] public Color LightColor { get; set; } = new(1f, 0.7f, 0.35f);
    [Export] public int LightRadius { get; set; } = 120;
    [Export] public float LightEnergy { get; set; } = 1.2f;
    /// <summary>Height above the feet the flame sits at.</summary>
    [Export] public float FlameHeight { get; set; } = 40f;
    [Export] public float Flicker { get; set; } = 0.1f;
    [Export] public StringName ActivateId { get; set; } = "";
    [Export] public string LitMessage { get; set; } = "";
    [Export] public AudioStream LightSound { get; set; }

    private StringName LitFlag => $"lit_{GetPath()}";

    private Sprite2D _sprite;
    private PointLight2D _light;
    private bool _lit;
    private double _time;

    public override void _Ready()
    {
        CollisionLayer = CollisionLayers.Interactables;
        CollisionMask = 0;
        Monitoring = false;
        float height = UnlitTexture?.GetHeight() ?? 32;

        _sprite = new Sprite2D
        {
            Texture = UnlitTexture,
            Centered = false,
            Offset = new Vector2(-(UnlitTexture?.GetWidth() ?? 32) * 0.5f, -height),
            TextureFilter = TextureFilterEnum.Nearest,
        };
        AddChild(_sprite);
        _light = new PointLight2D
        {
            Texture = Levels.Level.MakeLightTexture(LightRadius),
            Color = LightColor,
            Position = new Vector2(0, -FlameHeight),
            BlendMode = Light2D.BlendModeEnum.Add,
            Visible = false,
        };
        AddChild(_light);
        AddChild(new CollisionShape2D { Position = new Vector2(0, -height * 0.5f), Shape = new RectangleShape2D { Size = new Vector2(28, height) } });

        var prompt = new InteractPrompt
        {
            ThemeTypeVariation = "PromptLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            ZIndex = 5,
            OffsetLeft = -14,
            OffsetTop = -height - 14,
            OffsetRight = 14,
            OffsetBottom = -height - 2,
        };
        AddChild(prompt);
        Prompt = prompt;
        base._Ready();
        Interacted += Light;

        if (GameState.Instance.StoryFlags.Contains(LitFlag))
            SetLit(true);
    }

    public override void _Process(double delta)
    {
        if (!_lit || Flicker <= 0)
            return;
        _time += delta;
        _light.Energy = LightEnergy * (1f + Flicker * (Mathf.Sin((float)_time * 9f) * 0.5f + Mathf.Sin((float)_time * 21f + 0.7f) * 0.5f));
    }

    private void Light()
    {
        if (_lit)
            return;
        GameState.Instance.StoryFlags.Add(LitFlag);
        SetLit(true);
        AudioManager.Instance.PlaySfx(LightSound, false);
        if (!string.IsNullOrEmpty(LitMessage))
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, LitMessage);
        QuestManager.Instance.ReportProgress(QuestType.Activate, ActivateId);
        // Pop of light.
        _light.TextureScale = 0.2f;
        CreateTween().TweenProperty(_light, "texture_scale", 1f, 0.5).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    private void SetLit(bool lit)
    {
        _lit = lit;
        _light.Visible = lit;
        _light.Energy = LightEnergy;
        if (lit && LitTexture != null)
            _sprite.Texture = LitTexture;
        Enabled = !lit;
        SetFocused(false);
    }
}
