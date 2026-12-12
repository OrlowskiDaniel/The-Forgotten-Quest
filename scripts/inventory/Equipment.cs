using System.Collections.Generic;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Items;

/// <summary>Worn armour, one piece per ArmorSlot. Owned by GameState; announces EquipmentChanged.</summary>
public sealed class PlayerEquipment
{
	private readonly Dictionary<ArmorSlot, ArmorData> _worn = new();

	public IReadOnlyDictionary<ArmorSlot, ArmorData> Worn => _worn;

	public ArmorData Get(ArmorSlot slot) => _worn.GetValueOrDefault(slot);

	public int TotalDefense
	{
		get
		{
			int total = 0;
			foreach (ArmorData armor in _worn.Values)
				total += armor.Defense;
			return total;
		}
	}

	/// <summary>Run speed multiplier of everything worn (Windrunner Boots).</summary>
	public float SpeedMultiplier
	{
		get
		{
			float total = 1f;
			foreach (ArmorData armor in _worn.Values)
				total *= armor.MoveSpeedMultiplier > 0 ? armor.MoveSpeedMultiplier : 1f;
			return total;
		}
	}

	/// <summary>Jumps allowed in the air (Cloudstep Boots: 1 = double jump).</summary>
	public int ExtraJumps
	{
		get
		{
			int total = 0;
			foreach (ArmorData armor in _worn.Values)
				total += armor.ExtraJumps;
			return total;
		}
	}

	/// <summary>Recharge time of the hit-blocking ward (Warden's Aegis); 0 = no ward worn.</summary>
	public float BlockCooldown
	{
		get
		{
			float best = 0f;
			foreach (ArmorData armor in _worn.Values)
				if (armor.BlockCooldown > 0 && (best <= 0 || armor.BlockCooldown < best))
					best = armor.BlockCooldown;
			return best;
		}
	}

	/// <summary>Puts the armour on and returns the piece it replaced (or null).</summary>
	public ArmorData Equip(ArmorData armor)
	{
		if (armor == null)
			return null;
		ArmorData old = Get(armor.Slot);
		_worn[armor.Slot] = armor;
		Changed(armor.Slot);
		return old;
	}

	public ArmorData Unequip(ArmorSlot slot)
	{
		if (!_worn.Remove(slot, out ArmorData old))
			return null;
		Changed(slot);
		return old;
	}

	public void Clear()
	{
		var slots = new List<ArmorSlot>(_worn.Keys);
		_worn.Clear();
		foreach (ArmorSlot slot in slots)
			Changed(slot);
	}

	/// <summary>Damage after armour. A hit always does at least 1.</summary>
	public int Reduce(int damage) => damage <= 0 ? 0 : System.Math.Max(1, damage - TotalDefense);

	private static void Changed(ArmorSlot slot) =>
		EventBus.Instance?.EmitSignal(EventBus.SignalName.EquipmentChanged, (int)slot);
}
