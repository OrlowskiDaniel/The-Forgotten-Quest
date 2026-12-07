using Godot;
using TheForgottenQuest.Actors;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Components;
using TheForgottenQuest.Data;
using TheForgottenQuest.UI;
using TheForgottenQuest.Utils;

namespace TheForgottenQuest.Objects;

/// <summary>
/// A bed (the inn): in the evening or at night the player can sleep until morning, which skips the
/// night, heals fully and makes this the respawn point. During the day it only shows DayDialogue.
/// </summary>
[GlobalClass]
public partial class RestSpot : Interactable
{
    [Export] public string Title { get; set; } = "The Sleeping Fox Inn";
    [Export] public DialogueData DayDialogue { get; set; }
    /// <summary>Sleeping is offered from this time of day (0.7 = early evening) until morning.</summary>
    [Export(PropertyHint.Range, "0,1")] public float SleepFrom { get; set; } = 0.7f;
    [Export] public AudioStream SleepSound { get; set; }

    public override void _Ready()
    {
        base._Ready();
        Interacted += OnInteracted;
    }

    private bool CanSleep
    {
        get
        {
            DayNight clock = DayNight.Instance;
            return clock.IsNight || clock.TimeOfDay >= SleepFrom;
        }
    }

    private void OnInteracted()
    {
        if (!CanSleep)
        {
            if (DayDialogue != null)
                EventBus.Instance.EmitSignal(EventBus.SignalName.DialogueRequested, DayDialogue);
            return;
        }
        ChoiceMenu.Instance?.Open(Title, new[] { "Sleep until morning", "Not yet" }, choice =>
        {
            if (choice == 0)
                Sleep();
        });
    }

    private void Sleep()
    {
        AudioManager.Instance.PlaySfx(SleepSound, false);
        SceneManager.Instance.FadeThrough(() =>
        {
            DayNight.Instance.SetTime(DayNight.Instance.DayStart + 0.03f);
            if (GetTree().GetFirstNodeInGroup(Groups.Player) is Player player)
            {
                player.Health.Heal(player.Health.MaxHealth);
                if (SceneManager.Instance.CurrentLevel is { } level)
                    GameState.Instance.CheckpointScene = level.SceneFilePath;
                GameState.Instance.CheckpointPosition = player.GlobalPosition;
            }
            EventBus.Instance.EmitSignal(EventBus.SignalName.NotificationRequested, $"Day {DayNight.Instance.Day}: you wake up rested");
            SaveManager.Instance.RequestSave();
        }, 1.2f);
    }
}
