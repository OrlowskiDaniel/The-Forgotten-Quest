using Godot;

namespace TheForgottenQuest.Autoload;

/// <summary>
/// The day/night clock. Time runs only while a level is loaded and the game isn't paused; it lives in
/// GameState (TimeOfDay 0..1, Day) so it survives level changes and respawns.
/// 0 = midnight, 0.25 = sunrise, 0.5 = noon, 0.75 = sunset.
/// Levels tint the world with Tint (see Level.cs), NightLight turns lamps on with NightAmount and
/// EnemySpawner multiplies its rate by SpawnRateMultiplier.
/// </summary>
public partial class DayNight : Node
{
    public static DayNight Instance { get; private set; }

    /// <summary>Real seconds for one full day + night.</summary>
    [Export] public float DayLengthSeconds { get; set; } = 600f;
    /// <summary>Night runs from NightStart to DayStart (wrapping past midnight).</summary>
    [Export(PropertyHint.Range, "0,1")] public float DayStart { get; set; } = 0.23f;
    [Export(PropertyHint.Range, "0,1")] public float NightStart { get; set; } = 0.8f;
    /// <summary>Monsters spawn this many times as often at night.</summary>
    [Export] public float NightSpawnMultiplier { get; set; } = 2.5f;

    [ExportGroup("Colours")]
    [Export] public Color NightColor { get; set; } = new(0.22f, 0.26f, 0.48f);
    [Export] public Color DawnColor { get; set; } = new(0.95f, 0.72f, 0.66f);
    [Export] public Color DayColor { get; set; } = Colors.White;
    [Export] public Color DuskColor { get; set; } = new(1f, 0.68f, 0.48f);

    public float TimeOfDay => GameState.Instance.TimeOfDay;
    public int Day => GameState.Instance.Day;
    public bool IsNight { get; private set; }
    /// <summary>0 at full day, 1 at full night; fades through dawn and dusk. Lamps use it.</summary>
    public float NightAmount { get; private set; }
    /// <summary>Colour to multiply the world with (CanvasModulate).</summary>
    public Color Tint { get; private set; } = Colors.White;
    public float SpawnRateMultiplier => IsNight ? NightSpawnMultiplier : 1f;

    private Gradient _gradient;

    public override void _EnterTree() => Instance = this;

    public override void _Ready()
    {
        BuildGradient();
        IsNight = IsNightAt(TimeOfDay);
        UpdateLook();
    }

    public override void _Process(double delta)
    {
        if (SceneManager.Instance?.CurrentLevel == null || DayLengthSeconds <= 0)
            return;
        SetTime(TimeOfDay + (float)delta / DayLengthSeconds);
    }

    /// <summary>Jump to a time of day (e.g. sleeping until morning). Crossing dawn starts a new day.</summary>
    public void SetTime(float time)
    {
        GameState state = GameState.Instance;
        float before = state.TimeOfDay;
        if (time >= 1f)
            time -= 1f;
        state.TimeOfDay = Mathf.Clamp(time, 0f, 0.99999f);

        // Morning: crossed DayStart going forward (also across midnight).
        bool crossedDawn = before < DayStart ? time >= DayStart || time < before : time >= DayStart && time < before;
        if (crossedDawn)
        {
            state.Day++;
            EventBus.Instance.EmitSignal(EventBus.SignalName.DayStarted, state.Day);
        }

        bool night = IsNightAt(state.TimeOfDay);
        if (night != IsNight)
        {
            IsNight = night;
            if (night)
                EventBus.Instance.EmitSignal(EventBus.SignalName.NightStarted);
        }
        UpdateLook();
    }

    /// <summary>Call after GameState.ResetRun so the look matches the new start time.</summary>
    public void Refresh()
    {
        IsNight = IsNightAt(TimeOfDay);
        UpdateLook();
    }

    public bool IsNightAt(float time) => time >= NightStart || time < DayStart;

    /// <summary>"Morning", "Day", "Evening", "Night": for the HUD.</summary>
    public string PartOfDay
    {
        get
        {
            float t = TimeOfDay;
            if (IsNight)
                return "Night";
            if (t < DayStart + 0.07f)
                return "Morning";
            if (t > NightStart - 0.07f)
                return "Evening";
            return "Day";
        }
    }

    private void UpdateLook()
    {
        Tint = _gradient.Sample(TimeOfDay);
        // Night amount from how dark the tint is compared to full day.
        float brightness = (Tint.R + Tint.G + Tint.B) / 3f;
        float darkest = (NightColor.R + NightColor.G + NightColor.B) / 3f;
        NightAmount = Mathf.Clamp(Mathf.InverseLerp(1f, darkest, brightness), 0f, 1f);
    }

    private void BuildGradient()
    {
        float fade = 0.05f;
        _gradient = new Gradient();
        // Gradient starts with two points; set them, then add the rest.
        _gradient.SetOffset(0, 0f);
        _gradient.SetColor(0, NightColor);
        _gradient.SetOffset(1, 1f);
        _gradient.SetColor(1, NightColor);
        _gradient.AddPoint(DayStart - fade, NightColor);
        _gradient.AddPoint(DayStart + fade * 0.5f, DawnColor);
        _gradient.AddPoint(DayStart + fade * 2f, DayColor);
        _gradient.AddPoint(NightStart - fade * 2f, DayColor);
        _gradient.AddPoint(NightStart - fade * 0.5f, DuskColor);
        _gradient.AddPoint(NightStart + fade, NightColor);
    }
}
