using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>Title screen: New Game, Options, Controls, Quit. Main listens to NewGameRequested.</summary>
public partial class MainMenu : Control
{
    [Signal] public delegate void NewGameRequestedEventHandler();

    [Export] public AudioStream Music { get; set; }
    /// <summary>Scroll speed of the background layers (px/s), slowest first.</summary>
    [Export] public float[] LayerSpeeds { get; set; } = { 2f, 6f, 12f };

    private Control _buttons;
    private Button _newGame;
    private OptionsMenu _options;
    private ControlsMenu _controls;
    private Control[] _layers;

    public override void _Ready()
    {
        _buttons = GetNode<Control>("%ButtonPanel");
        _newGame = GetNode<Button>("%NewGameButton");
        _options = GetNode<OptionsMenu>("OptionsMenu");
        _controls = GetNode<ControlsMenu>("ControlsMenu");
        _layers = new[] { GetNode<Control>("Background/Layer1"), GetNode<Control>("Background/Layer2"), GetNode<Control>("Background/Layer3") };

        _newGame.Pressed += () => EmitSignal(SignalName.NewGameRequested);
        GetNode<Button>("%OptionsButton").Pressed += () => OpenSubmenu(_options);
        GetNode<Button>("%ControlsButton").Pressed += () => OpenSubmenu(_controls);
        GetNode<Button>("%QuitButton").Pressed += () => GetTree().Quit();
        _options.Closed += () => CloseSubmenu("%OptionsButton");
        _controls.Closed += () => CloseSubmenu("%ControlsButton");

        UiAudio.Wire(_buttons);
        VisibilityChanged += OnVisibilityChanged;
        OnVisibilityChanged();
    }

    public override void _Process(double delta)
    {
        // Slow parallax drift. Each layer texture is twice as wide as needed and wraps.
        for (int i = 0; i < _layers.Length; i++)
        {
            Control layer = _layers[i];
            float half = layer.Size.X * layer.Scale.X / 2f;
            float x = layer.Position.X - LayerSpeeds[i] * (float)delta;
            if (x <= -half)
                x += half;
            layer.Position = new Vector2(x, layer.Position.Y);
        }
    }

    private void OnVisibilityChanged()
    {
        if (!IsVisibleInTree())
            return;
        _options.Hide();
        _controls.Hide();
        _buttons.Show();
        AudioManager.Instance.PlayMusic(Music);
        _newGame.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void OpenSubmenu(Control submenu)
    {
        _buttons.Hide();
        submenu.Show();
    }

    private void CloseSubmenu(string buttonPath)
    {
        _buttons.Show();
        GetNode<Button>(buttonPath).GrabFocus();
    }
}
