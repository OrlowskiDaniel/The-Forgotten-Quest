using Godot;

namespace TheForgottenQuest.UI;

/// <summary>
/// A pixel-art bar (health, XP) drawn in code. When the value drops, the lost part flashes in
/// LossColor and then drains away, so the player sees how big the hit was. When it rises, the new
/// part grows in. Optional text ("8 / 10") is drawn centred on the bar.
/// </summary>
[GlobalClass]
public partial class StatBar : Control
{
    [Export] public Color FillColor { get; set; } = new("e83b3b");
    /// <summary>Lighter strip along the top of the fill.</summary>
    [Export] public Color HighlightColor { get; set; } = new("f68181");
    [Export] public Color LossColor { get; set; } = new("fbff86");
    [Export] public Color BackColor { get; set; } = new("2e222f");
    [Export] public Color BorderColor { get; set; } = new("0d0a10");
    [Export] public Color FrameColor { get; set; } = new("694f62");
    /// <summary>Fill blinks in this colour while the value is at or below LowFraction (low health warning).</summary>
    [Export] public Color LowColor { get; set; } = new("ffffff");
    [Export(PropertyHint.Range, "0,1")] public float LowFraction { get; set; }
    [Export] public float DrainDelay { get; set; } = 0.35f;
    [Export] public float DrainSpeed { get; set; } = 1.2f;
    [Export] public bool ShowText { get; set; } = true;

    public int Value { get; private set; }
    public int MaxValue { get; private set; } = 1;
    public string TextOverride { get; set; }

    private float _shown;   // fraction of the fill drawn solid
    private float _trail;   // fraction of the loss/gain trail
    private double _delayLeft;
    private double _time;

    public void SetValues(int value, int max, bool instant = false)
    {
        max = Mathf.Max(1, max);
        float target = Mathf.Clamp(value / (float)max, 0f, 1f);
        float before = _shown;
        Value = value;
        MaxValue = max;
        if (instant)
        {
            _shown = _trail = target;
        }
        else if (target < before)
        {
            // Lost: the solid part drops at once, the trail stays and drains after a moment.
            _trail = Mathf.Max(_trail, before);
            _shown = target;
            _delayLeft = DrainDelay;
        }
        else
        {
            // Gained: the trail jumps ahead, the solid part grows into it.
            _trail = target;
            _delayLeft = 0;
        }
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        float target = Value / (float)MaxValue;
        bool changed = false;
        if (_delayLeft > 0)
            _delayLeft -= delta;
        else if (_trail > target)
        {
            _trail = Mathf.MoveToward(_trail, target, DrainSpeed * (float)delta);
            changed = true;
        }
        if (_shown < target)
        {
            _shown = Mathf.MoveToward(_shown, target, DrainSpeed * (float)delta);
            changed = true;
        }
        if (changed || IsLow)
            QueueRedraw();
    }

    private bool IsLow => LowFraction > 0 && Value > 0 && Value <= MaxValue * LowFraction;

    public override void _Draw()
    {
        Vector2 size = Size.Floor();
        // Frame: dark outline, then a coloured rim, then the inside.
        DrawRect(new Rect2(Vector2.Zero, size), BorderColor);
        DrawRect(new Rect2(Vector2.One, size - Vector2.One * 2), FrameColor);
        var inner = new Rect2(Vector2.One * 2, size - Vector2.One * 4);
        DrawRect(inner, BackColor);

        float width = inner.Size.X;
        float solid = Mathf.Floor(width * _shown);
        float trail = Mathf.Floor(width * _trail);
        if (trail > solid)
            DrawRect(new Rect2(inner.Position + new Vector2(solid, 0), new Vector2(trail - solid, inner.Size.Y)), LossColor);

        Color fill = FillColor;
        if (IsLow && Mathf.PosMod(_time, 0.6) < 0.15)
            fill = fill.Lerp(LowColor, 0.6f);
        if (solid > 0)
        {
            DrawRect(new Rect2(inner.Position, new Vector2(solid, inner.Size.Y)), fill);
            DrawRect(new Rect2(inner.Position, new Vector2(solid, 1)), HighlightColor);
        }

        if (!ShowText)
            return;
        Font font = GetThemeDefaultFont();
        int fontSize = Mathf.Max(6, (int)inner.Size.Y + 2);
        string text = TextOverride ?? $"{Value} / {MaxValue}";
        Vector2 textSize = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
        Vector2 at = new Vector2(Mathf.Floor((size.X - textSize.X) / 2f), Mathf.Floor((size.Y + font.GetAscent(fontSize) - font.GetDescent(fontSize)) / 2f));
        DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, fontSize, 2, BorderColor);
        DrawString(font, at, text, HorizontalAlignment.Left, -1, fontSize, Colors.White);
    }
}
