using System.Text.RegularExpressions;
using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.UI;

/// <summary>
/// Shows DialogueData line by line with a typewriter effect. Opened through EventBus.DialogueRequested.
/// Advance with the interact/jump/attack keys or a click. Text may contain {action} placeholders,
/// e.g. "Press {jump} to jump", which become the currently bound key.
/// </summary>
public partial class DialogueBox : Control
{
    [Export] public float CharactersPerSecond { get; set; } = 40f;
    /// <summary>A blip every N visible characters.</summary>
    [Export] public int BlipEvery { get; set; } = 3;
    [Export] public AudioStream BlipSound { get; set; }
    [Export] public AudioStream QuestSound { get; set; }

    public bool IsOpen => Visible;

    private static readonly Regex Placeholder = new(@"\{([a-z_0-9]+)\}");

    private Label _name;
    private Label _text;
    private TextureRect _portrait;
    private Control _portraitFrame;
    private Control _continueHint;
    private DialogueData _dialogue;
    private int _lineIndex;
    private float _visible;
    private int _lastBlipAt;
    private ulong _openedFrame;

    public override void _Ready()
    {
        _name = GetNode<Label>("%Name");
        _text = GetNode<Label>("%Text");
        _portrait = GetNode<TextureRect>("%Portrait");
        _portraitFrame = GetNode<Control>("%PortraitFrame");
        _continueHint = GetNode<Control>("%ContinueHint");
        Hide();
        EventBus.Instance.DialogueRequested += Open;
    }

    public override void _ExitTree() => EventBus.Instance.DialogueRequested -= Open;

    public void Open(DialogueData dialogue)
    {
        if (IsOpen || dialogue == null || dialogue.Lines.Length == 0)
            return;
        _dialogue = dialogue;
        _lineIndex = 0;
        _name.Text = dialogue.SpeakerName;
        _name.GetParent<Control>().Visible = !string.IsNullOrEmpty(dialogue.SpeakerName);
        _portrait.Texture = dialogue.Portrait;
        _portraitFrame.Visible = dialogue.Portrait != null;
        _openedFrame = Engine.GetProcessFrames();
        ShowLine();
        Show();
        EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueStarted);
    }

    public override void _Process(double delta)
    {
        if (!IsOpen || IsLineComplete)
            return;
        _visible += CharactersPerSecond * (float)delta;
        _text.VisibleCharacters = (int)_visible;
        if (IsLineComplete)
            _continueHint.Show();
        else if (_text.VisibleCharacters - _lastBlipAt >= BlipEvery)
        {
            _lastBlipAt = _text.VisibleCharacters;
            AudioManager.Instance.PlaySfx(BlipSound);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsOpen || Engine.GetProcessFrames() == _openedFrame)
            return;
        bool advance = @event.IsActionPressed(InputActions.UiAccept) || @event.IsActionPressed(InputActions.Interact)
            || @event.IsActionPressed(InputActions.Attack) || @event.IsActionPressed(InputActions.Jump);
        if (!advance || @event.IsEcho())
            return;
        GetViewport().SetInputAsHandled();

        if (!IsLineComplete)
        {
            _visible = _text.GetTotalCharacterCount();
            _text.VisibleCharacters = -1;
            _continueHint.Show();
            return;
        }

        _lineIndex++;
        if (_lineIndex < _dialogue.Lines.Length)
            ShowLine();
        else
            Close();
    }

    private bool IsLineComplete => _text.VisibleCharacters < 0 || _text.VisibleCharacters >= _text.GetTotalCharacterCount();

    private void ShowLine()
    {
        _text.Text = FillPlaceholders(_dialogue.Lines[_lineIndex]);
        _visible = 0;
        _lastBlipAt = 0;
        _text.VisibleCharacters = 0;
        _continueHint.Hide();
    }

    private void Close()
    {
        Hide();
        DialogueData finished = _dialogue;
        _dialogue = null;

        if (finished.GivesQuest != null && !QuestManager.Instance.IsActive(finished.GivesQuest.Id)
            && !QuestManager.Instance.IsCompleted(finished.GivesQuest.Id))
        {
            QuestManager.Instance.StartQuest(finished.GivesQuest);
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"New quest: {finished.GivesQuest.Title}");
            AudioManager.Instance.PlaySfx(QuestSound, false);
        }
        if (finished.CompletesQuest != null)
            QuestManager.Instance.CompleteQuest(finished.CompletesQuest);

        EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueEnded);
    }

    /// <summary>"{interact}" becomes the key bound to the interact action, etc.</summary>
    private static string FillPlaceholders(string line) =>
        Placeholder.Replace(line, match =>
        {
            StringName action = match.Groups[1].Value;
            return InputMap.HasAction(action) ? Settings.GetPrimaryKeyName(action) : match.Value;
        });
}
