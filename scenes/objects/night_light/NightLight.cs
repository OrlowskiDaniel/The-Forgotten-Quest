using Godot;
using TheForgottenQuest.Autoload;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A warm light (lamp post, window, campfire) that fades in as night falls. Brings its own soft
/// round texture when none is set. Flickers a little when Flicker is above 0.
/// </summary>
public partial class NightLight : PointLight2D
{
    [Export] public float MaxEnergy { get; set; } = 1.1f;
    /// <summary>Light radius in pixels (only used for the generated texture).</summary>
    [Export] public int Radius { get; set; } = 64;
    /// <summary>Random energy wobble, 0 = steady (lamps), 0.15 = fire.</summary>
    [Export] public float Flicker { get; set; }
    /// <summary>Also shine a little during the day (fires).</summary>
    [Export] public float DayEnergy { get; set; }

    private double _time;

    public override void _Ready()
    {
        if (Texture == null)
            Texture = MakeTexture(Radius);
        if (Color == Colors.White)
            Color = new Color(1f, 0.78f, 0.48f);
        BlendMode = BlendModeEnum.Add;
        UpdateEnergy();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        UpdateEnergy();
    }

    private void UpdateEnergy()
    {
        float night = DayNight.Instance?.NightAmount ?? 0f;
        float energy = Mathf.Lerp(DayEnergy, MaxEnergy, night);
        if (Flicker > 0)
            energy *= 1f + Flicker * (Mathf.Sin((float)_time * 11f) * 0.5f + Mathf.Sin((float)_time * 23f + 1.3f) * 0.5f);
        Energy = energy;
        Visible = energy > 0.01f;
    }

    private static GradientTexture2D MakeTexture(int radius)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, new Color(1, 1, 1, 0));
        gradient.AddPoint(0.4f, new Color(1, 1, 1, 0.55f));
        return new GradientTexture2D
        {
            Gradient = gradient,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Width = radius * 2,
            Height = radius * 2,
        };
    }
}
