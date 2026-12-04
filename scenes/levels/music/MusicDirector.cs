using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Objects;

namespace TheForgottenQuest.Levels;

/// <summary>
/// Picks the level's music. Highest priority first:
///   1. a MusicZone the player stands in (house, campfire…), the one with the highest MusicPriority
///   2. fighting: CombatMusic while enemies fight the player (enemies call ReportCombat, getting hurt does too)
///   3. night: NightMusic while DayNight says it's night
///   4. day: a random track from DayPlaylist; when it ends another random one starts
/// Put one in a level (any child of the Level root); Level.Music is then ignored.
/// </summary>
public partial class MusicDirector : Node
{
    public static MusicDirector Current { get; private set; }

    [Export] public AudioStream[] DayPlaylist { get; set; } = System.Array.Empty<AudioStream>();
    [Export] public AudioStream NightMusic { get; set; }
    [Export] public AudioStream CombatMusic { get; set; }
    /// <summary>Combat music keeps playing this long after the last ReportCombat.</summary>
    [Export] public float CombatHoldSeconds { get; set; } = 6f;
    /// <summary>Silence between two day tracks.</summary>
    [Export] public float PlaylistGapSeconds { get; set; } = 2f;
    [Export] public float Crossfade { get; set; } = 1.5f;

    private readonly List<MusicZone> _zones = new();
    private double _combatLeft;
    private double _gapLeft;
    private AudioStream _dayTrack;
    private AudioStream _wanted;

    public override void _EnterTree() => Current = this;

    public override void _ExitTree()
    {
        if (Current == this)
            Current = null;
        AudioManager.Instance.MusicFinished -= OnTrackFinished;
    }

    public override void _Ready()
    {
        AudioManager.Instance.MusicFinished += OnTrackFinished;
        _dayTrack = PickDayTrack(null);
        Update(true);
    }

    public override void _Process(double delta)
    {
        if (_combatLeft > 0)
            _combatLeft -= delta;
        if (_gapLeft > 0)
        {
            _gapLeft -= delta;
            if (_gapLeft <= 0)
            {
                _wanted = null; // force the next day track to start
                Update(false);
                return;
            }
        }
        Update(false);
    }

    /// <summary>Enemies call this every frame (or every hit) while they are fighting the player.</summary>
    public void ReportCombat() => _combatLeft = CombatHoldSeconds;

    public static void ReportCombatIfAny() => Current?.ReportCombat();

    public void EnterZone(MusicZone zone)
    {
        if (!_zones.Contains(zone))
            _zones.Add(zone);
    }

    public void ExitZone(MusicZone zone) => _zones.Remove(zone);

    private void Update(bool instant)
    {
        if (_gapLeft > 0)
            return;
        AudioStream track = ChooseTrack(out bool loop);
        if (track == null || track == _wanted)
            return;
        _wanted = track;
        AudioManager.Instance.PlayMusic(track, instant ? 0.5f : Crossfade, loop);
    }

    private AudioStream ChooseTrack(out bool loop)
    {
        loop = true;
        MusicZone best = null;
        foreach (MusicZone zone in _zones)
            if (IsInstanceValid(zone) && zone.Music != null && (best == null || zone.MusicPriority > best.MusicPriority))
                best = zone;
        if (best != null)
            return best.Music;
        if (_combatLeft > 0 && CombatMusic != null)
            return CombatMusic;
        if (DayNight.Instance.IsNight && NightMusic != null)
            return NightMusic;

        // The playlist only moves on when a track ends, so loop it when there's just one.
        loop = DayPlaylist.Length <= 1;
        return _dayTrack;
    }

    private void OnTrackFinished()
    {
        // Only day tracks play without loop: wait a moment, then a different random one.
        _dayTrack = PickDayTrack(_dayTrack);
        _gapLeft = PlaylistGapSeconds;
    }

    private AudioStream PickDayTrack(AudioStream previous)
    {
        if (DayPlaylist.Length == 0)
            return null;
        if (DayPlaylist.Length == 1)
            return DayPlaylist[0];
        AudioStream next;
        do
            next = DayPlaylist[GD.RandRange(0, DayPlaylist.Length - 1)];
        while (next == previous);
        return next;
    }
}
