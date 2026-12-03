using Godot;

namespace TheForgottenQuest.Autoload;

/// <summary>Music with crossfade and pooled SFX. Buses (Master → Music, SFX) are in default_bus_layout.tres.</summary>
public partial class AudioManager : Node
{
    public static AudioManager Instance { get; private set; }

    public static readonly StringName MusicBus = "Music";
    public static readonly StringName SfxBus = "SFX";

    [Export] public int SfxPoolSize { get; set; } = 12;
    [Export] public float DefaultCrossfade { get; set; } = 1.0f;
    [Export] public float RandomPitchRange { get; set; } = 0.1f;

    private AudioStreamPlayer _musicA;
    private AudioStreamPlayer _musicB;
    private AudioStreamPlayer _currentMusic;
    private AudioStreamPlayer[] _sfxPool;
    private int _nextSfx;

    public override void _EnterTree() => Instance = this;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; // keep music running while paused

        _musicA = CreatePlayer(MusicBus);
        _musicB = CreatePlayer(MusicBus);
        _currentMusic = _musicA;

        _sfxPool = new AudioStreamPlayer[SfxPoolSize];
        for (int i = 0; i < SfxPoolSize; i++)
            _sfxPool[i] = CreatePlayer(SfxBus);
    }

    public void PlayMusic(AudioStream track, float fadeSeconds = -1f)
    {
        if (track == null || _currentMusic.Stream == track && _currentMusic.Playing)
            return;
        if (fadeSeconds < 0f)
            fadeSeconds = DefaultCrossfade;
        MakeLooping(track);

        AudioStreamPlayer from = _currentMusic;
        AudioStreamPlayer to = _currentMusic == _musicA ? _musicB : _musicA;
        to.Stream = track;
        to.VolumeDb = -80f;
        to.Play();

        Tween tween = CreateTween().SetParallel();
        tween.TweenProperty(to, "volume_db", 0f, fadeSeconds);
        tween.TweenProperty(from, "volume_db", -80f, fadeSeconds);
        tween.Chain().TweenCallback(Callable.From(from.Stop));
        _currentMusic = to;
    }

    public void StopMusic(float fadeSeconds = 0.5f)
    {
        AudioStreamPlayer player = _currentMusic;
        Tween tween = CreateTween();
        tween.TweenProperty(player, "volume_db", -80f, fadeSeconds);
        tween.TweenCallback(Callable.From(player.Stop));
    }

    public void PlaySfx(AudioStream sound, bool randomPitch = true)
    {
        if (sound == null)
            return;
        AudioStreamPlayer player = _sfxPool[_nextSfx];
        _nextSfx = (_nextSfx + 1) % _sfxPool.Length;
        player.Stream = sound;
        player.PitchScale = randomPitch ? 1f + (float)GD.RandRange(-RandomPitchRange, RandomPitchRange) : 1f;
        player.Play();
    }

    /// <summary>Linear volume 0..1 for a bus (for settings sliders).</summary>
    public static void SetBusVolume(StringName bus, float linear)
    {
        int index = AudioServer.GetBusIndex(bus);
        if (index >= 0)
            AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Mathf.Clamp(linear, 0f, 1f)));
    }

    /// <summary>Music files are imported without loop by default; turn looping on so tracks repeat.</summary>
    private static void MakeLooping(AudioStream track)
    {
        switch (track)
        {
            case AudioStreamMP3 mp3:
                mp3.Loop = true;
                break;
            case AudioStreamOggVorbis ogg:
                ogg.Loop = true;
                break;
            case AudioStreamWav wav when wav.LoopMode == AudioStreamWav.LoopModeEnum.Disabled:
                wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                wav.LoopBegin = 0;
                wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate);
                break;
        }
    }

    private AudioStreamPlayer CreatePlayer(StringName bus)
    {
        var player = new AudioStreamPlayer { Bus = bus };
        AddChild(player);
        return player;
    }
}
