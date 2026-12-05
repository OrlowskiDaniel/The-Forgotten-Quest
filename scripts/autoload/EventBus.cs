using Godot;
using TheForgottenQuest.Data;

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
	/// <summary>Any slot of the inventory changed (item added, removed, moved).</summary>
	[Signal] public delegate void InventoryChangedEventHandler();
	/// <summary>The hotbar slot in the player's hand changed (keys 1-9, mouse wheel), or its content did.</summary>
	[Signal] public delegate void HotbarSelectionChangedEventHandler(int slotIndex);
	/// <summary>Armour put on or taken off. slot = (int)ArmorSlot.</summary>
	[Signal] public delegate void EquipmentChangedEventHandler(int slot);
	[Signal] public delegate void QuestUpdatedEventHandler(StringName questId);
	[Signal] public delegate void QuestCompletedEventHandler(StringName questId);
	/// <summary>Anything (NPC, sign, door) asks the DialogueBox to show a conversation.</summary>
	[Signal] public delegate void DialogueRequestedEventHandler(DialogueData dialogue);
	[Signal] public delegate void DialogueStartedEventHandler();
	[Signal] public delegate void DialogueEndedEventHandler();
	[Signal] public delegate void BossDefeatedEventHandler();
	/// <summary>An enemy died. questTag is its Enemy.QuestTag (may be empty).</summary>
	[Signal] public delegate void EnemyKilledEventHandler(StringName enemyId, StringName questTag);
	/// <summary>Morning came (day = the new day number). Felled trees grow back.</summary>
	[Signal] public delegate void DayStartedEventHandler(int day);
	/// <summary>Evening ended: monsters spawn more until morning.</summary>
	[Signal] public delegate void NightStartedEventHandler();
	/// <summary>A full-screen menu (inventory, chest, quest journal) opened or closed.</summary>
	[Signal] public delegate void MenuToggledEventHandler(bool open);
	/// <summary>A chest (Objects.Chest) was opened: the inventory screen shows its slots.</summary>
	[Signal] public delegate void ChestOpenedEventHandler(Node2D chest);
	/// <summary>Short message popup in the HUD ("New quest: …", "Got Wooden Stick").</summary>
	[Signal] public delegate void NotificationRequestedEventHandler(string text);

	public override void _EnterTree() => Instance = this;
}
