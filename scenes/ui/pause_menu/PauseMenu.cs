using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>Esc during play: Resume, Options, Controls, Main Menu. Pauses the scene tree while open.</summary>
public partial class PauseMenu : Control
{
    [Signal] public delegate void MainMenuRequestedEventHandler();

    /// <summary>Main turns this on only while a level is being played.</summary>
    public bool CanPause { get; set; }

    private Control _buttons;
    private OptionsMenu _options;
    private ControlsMenu _controls;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _buttons = GetNode<Control>("%ButtonPanel");
        _options = GetNode<OptionsMenu>("OptionsMenu");
        _controls = GetNode<ControlsMenu>("ControlsMenu");

        GetNode<Button>("%ResumeButton").Pressed += Resume;
        GetNode<Button>("%OptionsButton").Pressed += () => OpenSubmenu(_options);
        GetNode<Button>("%ControlsButton").Pressed += () => OpenSubmenu(_controls);
        GetNode<Button>("%MainMenuButton").Pressed += () =>
        {
            Resume();
            EmitSignal(SignalName.MainMenuRequested);
        };
        _options.Closed += () => CloseSubmenu("%OptionsButton");
        _controls.Closed += () => CloseSubmenu("%ControlsButton");

        UiAudio.Wire(_buttons);
        Hide();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed(InputActions.Pause) || @event.IsEcho())
            return;
        if (Visible && _buttons.Visible)
        {
            GetViewport().SetInputAsHandled();
            UiAudio.PlayBack();
            Resume();
        }
        else if (!Visible && CanPause && !SceneManager.Instance.IsChanging)
        {
            GetViewport().SetInputAsHandled();
            Open();
        }
    }

    public void Open()
    {
        GetTree().Paused = true;
        _options.Hide();
        _controls.Hide();
        _buttons.Show();
        Show();
        UiAudio.PlayConfirm();
        GetNode<Button>("%ResumeButton").GrabFocus();
    }

    public void Resume()
    {
        Hide();
        GetTree().Paused = false;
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
