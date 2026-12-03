using System.Collections.Generic;
using Godot;

namespace TheForgottenQuest.Actors;

/// <summary>
/// The arc a swung weapon leaves behind: a ribbon between the blade's base and tip that fades out
/// in a fraction of a second. HeldItem feeds it one sample per rendered frame while the player is
/// attacking. Samples are stored in this node's space (a child of the Player), so the trail
/// moves with the player and is drawn additively over the body.
/// The body animation only changes pose ~14 times a second, so between two poses HeldItem adds
/// in-between samples rotated around the hand: the ribbon becomes a smooth curve, not a fan of lines.
/// </summary>
public partial class WeaponTrail : Node2D
{
    /// <summary>How long one sample stays visible.</summary>
    [Export] public float Lifetime { get; set; } = 0.14f;
    /// <summary>Fraction of the blade (from the hand) where the ribbon starts: 0 = hand, 1 = tip.</summary>
    [Export(PropertyHint.Range, "0,1")] public float InnerEdge { get; set; } = 0.35f;
    /// <summary>Width of the bright line along the tip edge.</summary>
    [Export] public float EdgeWidth { get; set; } = 1f;

    private readonly struct Sample
    {
        public readonly Vector2 Base;
        public readonly Vector2 Tip;
        public readonly double Time;

        public Sample(Vector2 basePoint, Vector2 tip, double time)
        {
            Base = basePoint;
            Tip = tip;
            Time = time;
        }
    }

    private readonly List<Sample> _samples = new();
    private Color _color = Colors.White;
    private double _now;

    public override void _Ready() =>
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    public void SetColor(Color color) => _color = color;

    /// <summary>Adds a blade position: hand and tip in this node's coordinate space.</summary>
    public void AddSample(Vector2 hand, Vector2 tip)
    {
        if (_color.A <= 0f)
            return;
        _samples.Add(new Sample(hand.Lerp(tip, InnerEdge), tip, _now));
    }

    /// <summary>Breaks the ribbon (next sample starts a new one), e.g. between two combo hits.</summary>
    public void Clear() => _samples.Clear();

    public override void _Process(double delta)
    {
        _now += delta;
        int expired = 0;
        while (expired < _samples.Count && _now - _samples[expired].Time > Lifetime)
            expired++;
        if (expired > 0)
            _samples.RemoveRange(0, expired);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_samples.Count < 2)
            return;

        // Each segment is two triangles (not one quad): when the hand moves against the swing the
        // quad can twist, and a twisted polygon fails to triangulate.
        var points = new Vector2[3];
        var colors = new Color[3];
        for (int i = 0; i < _samples.Count - 1; i++)
        {
            Sample a = _samples[i];
            Sample b = _samples[i + 1];
            if (a.Tip.DistanceSquaredTo(b.Tip) < 0.01f)
                continue;
            // Bright at the tip, transparent towards the hand.
            Color tipA = Fade(a);
            Color tipB = Fade(b);
            Color baseA = tipA with { A = 0f };
            Color baseB = tipB with { A = 0f };

            points[0] = a.Base; points[1] = a.Tip; points[2] = b.Tip;
            colors[0] = baseA; colors[1] = tipA; colors[2] = tipB;
            DrawPrimitive(points, colors, null);
            points[0] = a.Base; points[1] = b.Tip; points[2] = b.Base;
            colors[0] = baseA; colors[1] = tipB; colors[2] = baseB;
            DrawPrimitive(points, colors, null);
            DrawLine(a.Tip, b.Tip, tipB.Lightened(0.5f), EdgeWidth);
        }
    }

    private Color Fade(Sample sample)
    {
        float life = 1f - (float)((_now - sample.Time) / Lifetime);
        return _color with { A = _color.A * Mathf.Clamp(life, 0f, 1f) };
    }
}
