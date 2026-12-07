using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>
/// Title screen: Continue (only with a save file), New Game, Options, Controls, Quit.
/// Main listens to ContinueRequested and NewGameRequested. With a save file, New Game asks for a
/// second press before the old run is overwritten.
/// </summary>
public partial class MainMenu : Control
{
    [Signal] public delegate void NewGameRequestedEventHandler();
    [Signal] public delegate void ContinueRequestedEventHandler();

    [Export] public AudioStream Music { get; set; }
    /// <summary>Scroll speed of the background layers (px/s), slowest first.</summary>
    [Export] public float[] LayerSpeeds { get; set; } = { 2f, 6f, 12f };

    private Control _buttons;
    private Button _newGame;
    private Button _continue;
    private bool _confirmNewGame;
    private OptionsMenu _options;
    private ControlsMenu _controls;
    private Control[] _layers;

    public override void _Ready()
    {
        _buttons = GetNode<Control>("%ButtonPanel");
        _newGame = GetNode<Button>("%NewGameButton");
        _continue = GetNode<Button>("%ContinueButton");
        _options = GetNode<OptionsMenu>("OptionsMenu");
        _controls = GetNode<ControlsMenu>("ControlsMenu");
        _layers = new[] { GetNode<Control>("Background/Layer1"), GetNode<Control>("Background/Layer2"), GetNode<Control>("Background/Layer3") };

        _newGame.Pressed += OnNewGamePressed;
        _newGame.FocusExited += ResetNewGameButton;
        _newGame.MouseExited += ResetNewGameButton;
        _continue.Pressed += () => EmitSignal(SignalName.ContinueRequested);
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
        ResetNewGameButton();
        _continue.Visible = SaveManager.Instance.HasSave;
        _continue.Disabled = false;
        _continue.Text = "Continue";
        AudioManager.Instance.PlayMusic(Music);
        (_continue.Visible ? _continue : _newGame).CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>The save file couldn't be loaded (damaged, or from a newer version of the game).</summary>
    public void MarkSaveUnreadable()
    {
        _continue.Text = "Save can't be loaded";
        _continue.Disabled = true;
        _newGame.GrabFocus();
    }

    private void OnNewGamePressed()
    {
        if (SaveManager.Instance.HasSave && !_confirmNewGame)
        {
            // One more press to really start over: the autosave will replace the old run.
            _confirmNewGame = true;
            _newGame.Text = "Overwrite save?";
            return;
        }
        ResetNewGameButton();
        EmitSignal(SignalName.NewGameRequested);
    }

    private void ResetNewGameButton()
    {
        _confirmNewGame = false;
        _newGame.Text = "New Game";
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
