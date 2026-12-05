using System;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>
/// A small "what do you want?" box above the dialogue area: a title (who you talk to) and a list of
/// options, e.g. Talk / Ask for healing / Leave. Used by NPCs with services and by objects like the
/// inn bed. Up/down or the mouse to pick, interact/accept to choose, Esc to cancel (index -1).
/// While open the player can't move (it counts as a dialogue for the Player and the menus).
/// Usage: ChoiceMenu.Instance.Open("Sister Mira", new[] { "Talk", "Heal", "Leave" }, i => ...);
/// Built in code; the scene file only holds this script.
/// </summary>
public partial class ChoiceMenu : Control
{
    public static ChoiceMenu Instance { get; private set; }

    [Export] public int MenuWidth { get; set; } = 150;

    public bool IsOpen => Visible;

    private Label _title;
    private VBoxContainer _list;
    private Action<int> _onChosen;
    private ulong _openedFrame;

    public override void _EnterTree() => Instance = this;

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }

    public override void _Ready()
    {
        Build();
        Hide();
    }

    /// <summary>Shows the options; onChosen gets the chosen index, or -1 when cancelled.</summary>
    public void Open(string title, string[] options, Action<int> onChosen)
    {
        if (IsOpen || options.Length == 0)
            return;
        _onChosen = onChosen;
        _title.Text = title;
        _title.Visible = !string.IsNullOrEmpty(title);
        foreach (Node child in _list.GetChildren())
        {
            _list.RemoveChild(child);
            child.QueueFree();
        }
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            var button = new Button { Text = options[i], Alignment = HorizontalAlignment.Left };
            button.Pressed += () => Choose(index);
            button.MouseEntered += () => button.GrabFocus();
            button.FocusEntered += UiAudio.PlayMove;
            _list.AddChild(button);
        }
        _openedFrame = Engine.GetProcessFrames();
        Show();
        EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueStarted);
        // Next frame, so the key press that opened the menu doesn't also press the first button.
        Callable.From(() => (_list.GetChildOrNull<Button>(0))?.GrabFocus()).CallDeferred();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsOpen || @event.IsEcho() || Engine.GetProcessFrames() == _openedFrame)
            return;
        if (@event.IsActionPressed(InputActions.Pause))
        {
            GetViewport().SetInputAsHandled();
            Choose(-1);
        }
        else if (@event.IsActionPressed(InputActions.Interact) && GetViewport().GuiGetFocusOwner() is Button focused)
        {
            // Interact (E) works like accept even if the key isn't on ui_accept.
            GetViewport().SetInputAsHandled();
            focused.EmitSignal(BaseButton.SignalName.Pressed);
        }
    }

    private void Choose(int index)
    {
        if (!IsOpen)
            return;
        Hide();
        Action<int> callback = _onChosen;
        _onChosen = null;
        if (index >= 0)
            UiAudio.PlayConfirm();
        else
            UiAudio.PlayBack();
        EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueEnded);
        callback?.Invoke(index);
    }

    private void Build()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(MenuWidth, 0) };
        // Bottom centre, above where the dialogue box sits.
        panel.SetAnchorsPreset(LayoutPreset.CenterBottom);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Begin;
        panel.OffsetBottom = -86;
        AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 3);
        panel.AddChild(column);
        _title = MenuScreen.MakeLabel("", "HeaderLabel");
        _title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(_title);
        _list = new VBoxContainer();
        _list.AddThemeConstantOverride("separation", 2);
        column.AddChild(_list);
    }
}
