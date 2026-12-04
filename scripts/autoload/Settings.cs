using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Autoload;

/// <summary>
/// Player options that survive restarts: bus volumes, fullscreen and key bindings.
/// Stored in user://settings.cfg (on Windows: %APPDATA%/Godot/app_userdata/The Forgotten Quest/).
/// </summary>
public partial class Settings : Node
{
    public static Settings Instance { get; private set; }

    /// <summary>Emitted after a key binding changes, so labels like "Press E" can refresh.</summary>
    [Signal] public delegate void BindingsChangedEventHandler();

    private const string FilePath = "user://settings.cfg";
    private const string AudioSection = "audio";
    private const string VideoSection = "video";
    private const string InputSection = "input";

    /// <summary>Keyboard slots shown per action in the controls menu (primary + secondary key).</summary>
    public const int KeySlots = 2;

    /// <summary>Actions the player may rebind, in menu order.</summary>
    public static readonly StringName[] RebindableActions =
    {
        InputActions.MoveLeft, InputActions.MoveRight, InputActions.Jump,
        InputActions.Attack, InputActions.Use, InputActions.Dash, InputActions.Interact,
        InputActions.Inventory, InputActions.QuestLog, InputActions.Pause,
    };

    public float MasterVolume { get; private set; } = 0.8f;
    public float MusicVolume { get; private set; } = 0.7f;
    public float SfxVolume { get; private set; } = 0.8f;
    public bool Fullscreen { get; private set; }

    // Defaults from project.godot, captured before the saved bindings are applied.
    private readonly Dictionary<StringName, Godot.Collections.Array<InputEvent>> _defaultEvents = new();

    public override void _EnterTree() => Instance = this;

    public override void _Ready()
    {
        foreach (StringName action in RebindableActions)
            _defaultEvents[action] = InputMap.ActionGetEvents(action).Duplicate(true);

        Load();
        ApplyAudio();
        ApplyVideo();
    }

    // ---------- Audio / video ----------

    public void SetMasterVolume(float linear) { MasterVolume = linear; ApplyAudio(); }
    public void SetMusicVolume(float linear) { MusicVolume = linear; ApplyAudio(); }
    public void SetSfxVolume(float linear) { SfxVolume = linear; ApplyAudio(); }

    public void SetFullscreen(bool on)
    {
        Fullscreen = on;
        ApplyVideo();
    }

    private void ApplyAudio()
    {
        AudioManager.SetBusVolume("Master", MasterVolume);
        AudioManager.SetBusVolume(AudioManager.MusicBus, MusicVolume);
        AudioManager.SetBusVolume(AudioManager.SfxBus, SfxVolume);
    }

    private void ApplyVideo()
    {
        // The editor's embedded game window can't go fullscreen; skip there to avoid warnings.
        if (Engine.IsEmbeddedInEditor())
            return;
        DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    // ---------- Key bindings ----------

    /// <summary>The keyboard events of an action, in order (slot 0 = primary).</summary>
    public static List<InputEventKey> GetKeys(StringName action)
    {
        var keys = new List<InputEventKey>();
        foreach (InputEvent ev in InputMap.ActionGetEvents(action))
            if (ev is InputEventKey key)
                keys.Add(key);
        return keys;
    }

    /// <summary>Put a key into a slot of an action. The same key is removed from other actions to avoid conflicts.</summary>
    public void Rebind(StringName action, int slot, Key physicalKey)
    {
        foreach (StringName other in RebindableActions)
        {
            foreach (InputEventKey existing in GetKeys(other))
                if (existing.PhysicalKeycode == physicalKey)
                    InputMap.ActionEraseEvent(other, existing);
        }

        List<InputEventKey> keys = GetKeys(action);
        if (slot < keys.Count)
            InputMap.ActionEraseEvent(action, keys[slot]);

        // Rebuild the action so the slot order stays: keys first (in slot order), then mouse buttons.
        keys = GetKeys(action);
        var others = new List<InputEvent>();
        foreach (InputEvent ev in InputMap.ActionGetEvents(action))
            if (ev is not InputEventKey)
                others.Add(ev);

        keys.Insert(Mathf.Min(slot, keys.Count), new InputEventKey { PhysicalKeycode = physicalKey });
        InputMap.ActionEraseEvents(action);
        foreach (InputEventKey key in keys)
            InputMap.ActionAddEvent(action, key);
        foreach (InputEvent ev in others)
            InputMap.ActionAddEvent(action, ev);

        SyncUiAccept();
        Save();
        EmitSignal(SignalName.BindingsChanged);
    }

    public void ResetBindings()
    {
        foreach (var (action, events) in _defaultEvents)
        {
            InputMap.ActionEraseEvents(action);
            foreach (InputEvent ev in events)
                InputMap.ActionAddEvent(action, (InputEvent)ev.Duplicate());
        }
        SyncUiAccept();
        Save();
        EmitSignal(SignalName.BindingsChanged);
    }

    /// <summary>Human-readable name of the primary binding, e.g. "E" or "Space". Used in prompts and tutorial text.</summary>
    public static string GetPrimaryKeyName(StringName action)
    {
        foreach (InputEvent ev in InputMap.ActionGetEvents(action))
            return EventToText(ev);
        return "?";
    }

    public static string EventToText(InputEvent ev) => ev switch
    {
        InputEventKey key => OS.GetKeycodeString(key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode),
        InputEventMouseButton { ButtonIndex: MouseButton.Left } => "Left Mouse",
        InputEventMouseButton { ButtonIndex: MouseButton.Right } => "Right Mouse",
        InputEventMouseButton { ButtonIndex: MouseButton.WheelUp } => "Wheel Up",
        InputEventMouseButton { ButtonIndex: MouseButton.WheelDown } => "Wheel Down",
        InputEventMouseButton mouse => $"Mouse {(int)mouse.ButtonIndex}",
        _ => ev.AsText(),
    };

    /// <summary>Dialogue can be advanced with whatever key is bound to interact or jump.</summary>
    private static void SyncUiAccept()
    {
        StringName accept = InputActions.UiAccept;
        InputMap.ActionEraseEvents(accept);
        InputMap.ActionAddEvent(accept, new InputEventKey { PhysicalKeycode = Key.Enter });
        InputMap.ActionAddEvent(accept, new InputEventKey { PhysicalKeycode = Key.KpEnter });
        foreach (StringName action in new[] { InputActions.Interact, InputActions.Jump })
            foreach (InputEventKey key in GetKeys(action))
                InputMap.ActionAddEvent(accept, new InputEventKey { PhysicalKeycode = key.PhysicalKeycode });
    }

    // ---------- Save / load ----------

    public void Save()
    {
        var config = new ConfigFile();
        config.SetValue(AudioSection, "master", MasterVolume);
        config.SetValue(AudioSection, "music", MusicVolume);
        config.SetValue(AudioSection, "sfx", SfxVolume);
        config.SetValue(VideoSection, "fullscreen", Fullscreen);
        foreach (StringName action in RebindableActions)
        {
            var codes = new Godot.Collections.Array<long>();
            foreach (InputEventKey key in GetKeys(action))
                codes.Add((long)key.PhysicalKeycode);
            config.SetValue(InputSection, action, codes);
        }
        config.Save(FilePath);
    }

    private void Load()
    {
        var config = new ConfigFile();
        if (config.Load(FilePath) != Error.Ok)
            return;

        MasterVolume = (float)config.GetValue(AudioSection, "master", MasterVolume);
        MusicVolume = (float)config.GetValue(AudioSection, "music", MusicVolume);
        SfxVolume = (float)config.GetValue(AudioSection, "sfx", SfxVolume);
        Fullscreen = (bool)config.GetValue(VideoSection, "fullscreen", Fullscreen);

        foreach (StringName action in RebindableActions)
        {
            if (!config.HasSectionKey(InputSection, action))
                continue;
            var codes = (Godot.Collections.Array)config.GetValue(InputSection, action);
            foreach (InputEventKey key in GetKeys(action))
                InputMap.ActionEraseEvent(action, key);
            // Keys go before the remaining (mouse) events so slot order is kept.
            var others = InputMap.ActionGetEvents(action).Duplicate();
            InputMap.ActionEraseEvents(action);
            foreach (Variant code in codes)
                InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = (Key)(long)code });
            foreach (InputEvent ev in others)
                InputMap.ActionAddEvent(action, ev);
        }
        SyncUiAccept();
    }
}
