using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>Volume sliders and fullscreen toggle. Values are saved when the menu closes.</summary>
public partial class OptionsMenu : Control
{
    [Signal] public delegate void ClosedEventHandler();

    private HSlider _master;
    private HSlider _music;
    private HSlider _sfx;
    private CheckButton _fullscreen;
    private Label _masterValue;
    private Label _musicValue;
    private Label _sfxValue;

    public override void _Ready()
    {
        _master = GetNode<HSlider>("%MasterSlider");
        _music = GetNode<HSlider>("%MusicSlider");
        _sfx = GetNode<HSlider>("%SfxSlider");
        _fullscreen = GetNode<CheckButton>("%FullscreenCheck");
        _masterValue = GetNode<Label>("%MasterValue");
        _musicValue = GetNode<Label>("%MusicValue");
        _sfxValue = GetNode<Label>("%SfxValue");

        _master.ValueChanged += v => { Settings.Instance.SetMasterVolume((float)v); UpdateLabels(); };
        _music.ValueChanged += v => { Settings.Instance.SetMusicVolume((float)v); UpdateLabels(); };
        _sfx.ValueChanged += v => { Settings.Instance.SetSfxVolume((float)v); UpdateLabels(); UiAudio.PlayMove(); };
        _fullscreen.Toggled += on => Settings.Instance.SetFullscreen(on);
        if (Engine.IsEmbeddedInEditor())
        {
            // The editor's Game tab can't switch to fullscreen; turn off "Embed Game on Next Play" to test it.
            _fullscreen.Disabled = true;
            _fullscreen.TooltipText = "Unavailable while the game runs embedded in the editor.";
        }
        GetNode<Button>("%BackButton").Pressed += Close;

        UiAudio.Wire(this);
        VisibilityChanged += OnVisibilityChanged;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && (@event.IsActionPressed("ui_cancel") || @event.IsActionPressed(InputActions.Pause)))
        {
            GetViewport().SetInputAsHandled();
            UiAudio.PlayBack();
            Close();
        }
    }

    private void OnVisibilityChanged()
    {
        if (!IsVisibleInTree())
            return;
        Settings s = Settings.Instance;
        _master.SetValueNoSignal(s.MasterVolume);
        _music.SetValueNoSignal(s.MusicVolume);
        _sfx.SetValueNoSignal(s.SfxVolume);
        _fullscreen.SetPressedNoSignal(s.Fullscreen);
        UpdateLabels();
        _master.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void UpdateLabels()
    {
        _masterValue.Text = $"{Mathf.RoundToInt(_master.Value * 100)}%";
        _musicValue.Text = $"{Mathf.RoundToInt(_music.Value * 100)}%";
        _sfxValue.Text = $"{Mathf.RoundToInt(_sfx.Value * 100)}%";
    }

    private void Close()
    {
        Settings.Instance.Save();
        Hide();
        EmitSignal(SignalName.Closed);
    }
}
