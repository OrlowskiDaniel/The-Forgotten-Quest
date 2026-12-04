using Godot;

namespace TheForgottenQuest.Autoload;

/// <summary>Music with crossfade and pooled SFX. Buses (Master → Music, SFX) are in default_bus_layout.tres.</summary>
public partial class AudioManager : Node
{
	public static AudioManager Instance { get; private set; }

	/// <summary>A track played with loop = false reached its end (MusicDirector picks the next one).</summary>
	[Signal] public delegate void MusicFinishedEventHandler();

	public static readonly StringName MusicBus = "Music";
	public static readonly StringName SfxBus = "SFX";

	[Export] public int SfxPoolSize { get; set; } = 12;
	[Export] public float DefaultCrossfade { get; set; } = 1.0f;
	[Export] public float RandomPitchRange { get; set; } = 0.1f;

	private AudioStreamPlayer _musicA;
	private AudioStreamPlayer _musicB;
	private AudioStreamPlayer _currentMusic;
	// The running crossfade: killed when the music changes again before it ends, otherwise its
	// "stop the old player" step would stop the player that is now fading in.
	private Tween _musicTween;
	private AudioStreamPlayer[] _sfxPool;
	private int _nextSfx;

	public override void _EnterTree() => Instance = this;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always; // keep music running while paused

		_musicA = CreatePlayer(MusicBus);
		_musicB = CreatePlayer(MusicBus);
		_musicA.Finished += () => OnMusicFinished(_musicA);
		_musicB.Finished += () => OnMusicFinished(_musicB);
		_currentMusic = _musicA;

		_sfxPool = new AudioStreamPlayer[SfxPoolSize];
		for (int i = 0; i < SfxPoolSize; i++)
			_sfxPool[i] = CreatePlayer(SfxBus);
	}

	/// <summary>The track playing (or fading in) right now.</summary>
	public AudioStream CurrentMusic => _currentMusic.Playing ? _currentMusic.Stream : null;

	/// <summary>Crossfades to a track. loop = false plays it once and then emits MusicFinished.</summary>
	public void PlayMusic(AudioStream track, float fadeSeconds = -1f, bool loop = true)
	{
		if (track == null || _currentMusic.Stream == track && _currentMusic.Playing)
			return;
		if (fadeSeconds < 0f)
			fadeSeconds = DefaultCrossfade;
		SetLooping(track, loop);

		AudioStreamPlayer from = _currentMusic;
		AudioStreamPlayer to = _currentMusic == _musicA ? _musicB : _musicA;
		to.Stream = track;
		to.VolumeDb = -80f;
		to.Play();

		_musicTween?.Kill();
		_musicTween = CreateTween().SetParallel();
		_musicTween.TweenProperty(to, "volume_db", 0f, fadeSeconds);
		_musicTween.TweenProperty(from, "volume_db", -80f, fadeSeconds);
		_musicTween.Chain().TweenCallback(Callable.From(from.Stop));
		_currentMusic = to;
	}

	public void StopMusic(float fadeSeconds = 0.5f)
	{
		AudioStreamPlayer player = _currentMusic;
		_musicTween?.Kill();
		(player == _musicA ? _musicB : _musicA).Stop(); // a crossfade may have been halfway
		_musicTween = CreateTween();
		_musicTween.TweenProperty(player, "volume_db", -80f, fadeSeconds);
		_musicTween.TweenCallback(Callable.From(player.Stop));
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

	/// <summary>Music files are imported without loop by default; turn looping on so tracks repeat
	/// (or off, for playlist tracks that should end).</summary>
	private static void SetLooping(AudioStream track, bool loop)
	{
		switch (track)
		{
			case AudioStreamMP3 mp3:
				mp3.Loop = loop;
				break;
			case AudioStreamOggVorbis ogg:
				ogg.Loop = loop;
				break;
			case AudioStreamWav wav when !loop:
				wav.LoopMode = AudioStreamWav.LoopModeEnum.Disabled;
				break;
			case AudioStreamWav wav when wav.LoopMode == AudioStreamWav.LoopModeEnum.Disabled:
				wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
				wav.LoopBegin = 0;
				wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate);
				break;
		}
	}

	private void OnMusicFinished(AudioStreamPlayer player)
	{
		if (player == _currentMusic)
			EmitSignal(SignalName.MusicFinished);
	}

	private AudioStreamPlayer CreatePlayer(StringName bus)
	{
		var player = new AudioStreamPlayer { Bus = bus };
		AddChild(player);
		return player;
	}
}
