using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>
/// Base for the full-screen in-game menus (inventory, chest, quest journal): opened and closed with
/// their own key, closed with Esc too. The game pauses while one is open and only one can be open.
/// Main turns CanOpen on only while a level is being played. Put these after PauseMenu in main.tscn
/// so they see Esc first.
/// </summary>
public abstract partial class MenuScreen : Control
{
    /// <summary>The menu that is open right now, if any.</summary>
    public static MenuScreen OpenMenu { get; private set; }

    public bool CanOpen { get; set; }

    /// <summary>The input action that toggles this menu.</summary>
    protected abstract StringName ToggleAction { get; }

    private bool _inDialogue;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        MouseFilter = MouseFilterEnum.Stop;
        Hide();
        EventBus.Instance.DialogueStarted += OnDialogueStarted;
        EventBus.Instance.DialogueEnded += OnDialogueEnded;
    }

    public override void _ExitTree()
    {
        EventBus.Instance.DialogueStarted -= OnDialogueStarted;
        EventBus.Instance.DialogueEnded -= OnDialogueEnded;
        if (OpenMenu == this)
            OpenMenu = null;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsEcho())
            return;
        if (Visible)
        {
            if (@event.IsActionPressed(ToggleAction) || @event.IsActionPressed(InputActions.Pause))
            {
                GetViewport().SetInputAsHandled();
                Close();
            }
            return;
        }
        if (@event.IsActionPressed(ToggleAction) && CanOpenNow())
        {
            GetViewport().SetInputAsHandled();
            Open();
        }
    }

    protected bool CanOpenNow() => CanOpen && OpenMenu == null && !_inDialogue && !GetTree().Paused
        && !SceneManager.Instance.IsChanging && GameState.Instance.Health > 0;

    public virtual void Open()
    {
        OpenMenu = this;
        GetTree().Paused = true;
        Show();
        UiAudio.PlayConfirm();
        OnOpened();
        EventBus.Instance.EmitSignal(EventBus.SignalName.MenuToggled, true);
    }

    public virtual void Close()
    {
        if (!Visible)
            return;
        OnClosing();
        Hide();
        if (OpenMenu == this)
            OpenMenu = null;
        GetTree().Paused = false;
        UiAudio.PlayBack();
        EventBus.Instance.EmitSignal(EventBus.SignalName.MenuToggled, false);
    }

    /// <summary>Close without sounds or side effects on the game (returning to the main menu).</summary>
    public void ForceClose()
    {
        if (!Visible)
            return;
        OnClosing();
        Hide();
        if (OpenMenu == this)
            OpenMenu = null;
    }

    protected virtual void OnOpened() { }
    protected virtual void OnClosing() { }

    private void OnDialogueStarted() => _inDialogue = true;
    private void OnDialogueEnded() => _inDialogue = false;

    // ---------- Shared look ----------

    public static Label MakeLabel(string text, string variation = "", Color? color = null)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        if (!string.IsNullOrEmpty(variation))
            label.ThemeTypeVariation = variation;
        if (color is { } c)
            label.AddThemeColorOverride("font_color", c);
        return label;
    }

    public static StyleBoxFlat MakeSlotStyle(Color background, Color border)
    {
        var style = new StyleBoxFlat { BgColor = background, BorderColor = border };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(2);
        return style;
    }
}
