using Godot;

namespace TheForgottenQuest.Autoload;

/// <summary>
/// Global signals only, no state. UI and managers listen here instead of referencing the player directly.
/// Remember to unsubscribe (-=) in _ExitTree() when a scene subscribes with +=.
/// </summary>
public partial class EventBus : Node
{
    public static EventBus Instance { get; private set; }

    [Signal] public delegate void PlayerHealthChangedEventHandler(int current, int max);
    [Signal] public delegate void PlayerDiedEventHandler();
    [Signal] public delegate void XpChangedEventHandler(int xp, int xpToNextLevel);
    [Signal] public delegate void LevelUpEventHandler(int newLevel);
    [Signal] public delegate void ItemPickedEventHandler(StringName itemId);
    [Signal] public delegate void WeaponChangedEventHandler(int slotIndex);
    [Signal] public delegate void QuestUpdatedEventHandler(StringName questId);
    [Signal] public delegate void QuestCompletedEventHandler(StringName questId);
    [Signal] public delegate void DialogueStartedEventHandler();
    [Signal] public delegate void DialogueEndedEventHandler();
    [Signal] public delegate void BossDefeatedEventHandler();

    public override void _EnterTree() => Instance = this;
}
