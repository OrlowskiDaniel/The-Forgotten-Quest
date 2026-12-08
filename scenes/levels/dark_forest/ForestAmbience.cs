using Godot;
using TheForgottenQuest.Autoload;

namespace TheForgottenQuest.Levels;

/// <summary>
/// Atmosphere for the Dark Forest that follows the camera: drifting fireflies (they glow, so they
/// show in the dark), falling leaves and a looping ambience sound (wind, owls, creaking branches).
/// Fireflies come out more at night.
/// </summary>
public partial class ForestAmbience : Node2D
{
    [Export] public Color FireflyColor { get; set; } = new(0.85f, 1f, 0.5f);
    [Export] public Color LeafColor { get; set; } = new("19382b");
    [Export] public int Fireflies { get; set; } = 28;
    [Export] public int Leaves { get; set; } = 14;
    [Export] public AudioStream AmbienceLoop { get; set; }
    [Export(PropertyHint.Range, "-40,0")] public float AmbienceVolumeDb { get; set; } = -14f;

    private CpuParticles2D _fireflies;
    private CpuParticles2D _leaves;
    private AudioStreamPlayer _ambience;

    public override void _Ready()
    {
        ZIndex = 4;
        _fireflies = new CpuParticles2D
        {
            Amount = Fireflies,
            Lifetime = 6.0,
            Preprocess = 6.0,
            LocalCoords = false,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(360, 190),
            Direction = Vector2.Up,
            Spread = 180f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 3f,
            InitialVelocityMax = 10f,
            OrbitVelocityMin = -0.05f,
            OrbitVelocityMax = 0.05f,
            ScaleAmountMin = 1f,
            ScaleAmountMax = 1.6f,
            Color = FireflyColor,
            ColorRamp = Blink(FireflyColor),
            // Additive: they glow on top of the dark.
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded },
        };
        AddChild(_fireflies);

        _leaves = new CpuParticles2D
        {
            Amount = Leaves,
            Lifetime = 7.0,
            Preprocess = 7.0,
            LocalCoords = false,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(380, 10),
            Position = new Vector2(0, -210),
            Direction = new Vector2(-0.3f, 1f),
            Spread = 25f,
            Gravity = new Vector2(-6, 14),
            InitialVelocityMin = 10f,
            InitialVelocityMax = 24f,
            AngularVelocityMin = -90f,
            AngularVelocityMax = 90f,
            ScaleAmountMin = 2f,
            ScaleAmountMax = 3f,
            Color = LeafColor.Lightened(0.15f),
        };
        AddChild(_leaves);

        if (AmbienceLoop != null)
        {
            _ambience = new AudioStreamPlayer { Stream = AmbienceLoop, Bus = AudioManager.SfxBus, VolumeDb = AmbienceVolumeDb };
            AddChild(_ambience);
            _ambience.Finished += () => _ambience.Play(); // loop even if the import doesn't
            _ambience.Play();
        }
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera2D() is { } camera)
            GlobalPosition = camera.GetScreenCenterPosition();
        float night = DayNight.Instance?.NightAmount ?? 0f;
        _fireflies.SpeedScale = 1f;
        _fireflies.Modulate = new Color(1, 1, 1, 0.45f + 0.55f * night);
    }

    private static Gradient Blink(Color color)
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(color, 0f));
        ramp.SetColor(1, new Color(color, 0f));
        ramp.AddPoint(0.2f, new Color(color, 1f));
        ramp.AddPoint(0.4f, new Color(color, 0.2f));
        ramp.AddPoint(0.6f, new Color(color, 1f));
        ramp.AddPoint(0.85f, new Color(color, 0.3f));
        return ramp;
    }
}
