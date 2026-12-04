using System.Collections.Generic;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>
/// Lists the rebindable actions with a primary and secondary key. Click a key, then press the new key
/// (Esc cancels). Mouse bindings (e.g. Left Mouse for attack) are kept and shown as a note.
/// </summary>
public partial class ControlsMenu : Control
{
    [Signal] public delegate void ClosedEventHandler();

    private static readonly Dictionary<string, string> ActionLabels = new()
    {
        ["move_left"] = "Move left",
        ["move_right"] = "Move right",
        ["jump"] = "Jump",
        ["attack"] = "Attack",
        ["use"] = "Use item / tool",
        ["dash"] = "Dash",
        ["interact"] = "Talk / Interact",
        ["inventory"] = "Inventory",
        ["quest_log"] = "Quest journal",
        ["pause"] = "Pause",
    };

    private GridContainer _grid;
    private Label _hint;
    private Button _waitingButton;
    private StringName _waitingAction;
    private int _waitingSlot;

    public override void _Ready()
    {
        _grid = GetNode<GridContainer>("%Grid");
        _hint = GetNode<Label>("%Hint");
        GetNode<Button>("%BackButton").Pressed += Close;
        GetNode<Button>("%ResetButton").Pressed += () =>
        {
            Settings.Instance.ResetBindings();
            BuildRows();
        };
        VisibilityChanged += OnVisibilityChanged;
        UiAudio.Wire(GetNode("%Footer"));
    }

    private void OnVisibilityChanged()
    {
        if (!IsVisibleInTree())
            return;
        CancelWaiting();
        BuildRows();
    }

    private void BuildRows()
    {
        foreach (Node child in _grid.GetChildren())
        {
            _grid.RemoveChild(child);
            child.QueueFree();
        }

        Button first = null;
        foreach (StringName action in Settings.RebindableActions)
        {
            _grid.AddChild(new Label { Text = ActionLabels.GetValueOrDefault(action.ToString(), action.ToString()), SizeFlagsHorizontal = SizeFlags.ExpandFill });

            List<InputEventKey> keys = Settings.GetKeys(action);
            for (int slot = 0; slot < Settings.KeySlots; slot++)
            {
                var button = new Button
                {
                    Text = slot < keys.Count ? Settings.EventToText(keys[slot]) : "-",
                    CustomMinimumSize = new Vector2(84, 0),
                };
                StringName boundAction = action;
                int boundSlot = slot;
                button.Pressed += () => StartWaiting(button, boundAction, boundSlot);
                _grid.AddChild(button);
                first ??= button;
            }

            string mouse = "";
            foreach (InputEvent ev in InputMap.ActionGetEvents(action))
                if (ev is InputEventMouseButton)
                    mouse = Settings.EventToText(ev);
            _grid.AddChild(new Label { Text = mouse, ThemeTypeVariation = "HintLabel" });
        }

        UiAudio.Wire(_grid);
        first?.CallDeferred(Control.MethodName.GrabFocus);
        _hint.Text = "Click a key to change it.";
    }

    private void StartWaiting(Button button, StringName action, int slot)
    {
        CancelWaiting();
        _waitingButton = button;
        _waitingAction = action;
        _waitingSlot = slot;
        button.Text = "...";
        _hint.Text = "Press a key (Esc to cancel)";
    }

    private void CancelWaiting()
    {
        if (_waitingButton == null)
            return;
        _waitingButton = null;
        BuildRows();
    }

    public override void _Input(InputEvent @event)
    {
        // _Input (not _UnhandledInput) so the key isn't eaten by button focus navigation first.
        if (_waitingButton == null || @event is not InputEventKey { Pressed: true, Echo: false } key)
            return;
        GetViewport().SetInputAsHandled();

        if (key.PhysicalKeycode == Key.Escape && _waitingAction != InputActions.Pause)
        {
            CancelWaiting();
            return;
        }
        Settings.Instance.Rebind(_waitingAction, _waitingSlot, key.PhysicalKeycode);
        _waitingButton = null;
        BuildRows();
        UiAudio.PlayConfirm();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && _waitingButton == null
            && (@event.IsActionPressed("ui_cancel") || @event.IsActionPressed(InputActions.Pause)))
        {
            GetViewport().SetInputAsHandled();
            UiAudio.PlayBack();
            Close();
        }
    }

    private void Close()
    {
        CancelWaiting();
        Hide();
        EmitSignal(SignalName.Closed);
    }
}
