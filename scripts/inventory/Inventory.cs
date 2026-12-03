using Godot;
using TheForgottenQuest.Autoload;
using TheForgottenQuest.Data;

namespace TheForgottenQuest.Items;

/// <summary>One filled inventory slot.</summary>
public sealed class ItemStack
{
    public ItemData Item { get; }
    public int Count { get; set; }

    public ItemStack(ItemData item, int count)
    {
        Item = item;
        Count = count;
    }
}

/// <summary>
/// The player's items. Slots 0-8 are the hotbar (keys 1-9), the rest is the backpack.
/// Owned by GameState so it survives level changes. Changes are announced on the EventBus
/// (InventoryChanged, HotbarSelectionChanged).
/// </summary>
public sealed class PlayerInventory
{
    public const int HotbarSize = 9;
    public const int BackpackSize = 27;
    public const int Size = HotbarSize + BackpackSize;

    private readonly ItemStack[] _slots = new ItemStack[Size];

    public int SelectedSlot { get; private set; }
    public ItemStack Selected => _slots[SelectedSlot];
    public ItemData SelectedItem => Selected?.Item;
    /// <summary>The selected item if it can attack (weapons and tools), else null.</summary>
    public WeaponData SelectedWeapon => SelectedItem as WeaponData;

    public ItemStack GetSlot(int index) => index >= 0 && index < Size ? _slots[index] : null;

    /// <summary>Adds items: tops up existing stacks first, then the first empty slot (hotbar before backpack).
    /// Returns how many did NOT fit.</summary>
    public int Add(ItemData item, int count = 1)
    {
        if (item == null || count <= 0)
            return 0;
        bool selectedWasEmpty = Selected == null;

        for (int i = 0; i < Size && count > 0; i++)
        {
            ItemStack stack = _slots[i];
            if (stack == null || stack.Item.Key != item.Key || stack.Count >= item.MaxStack)
                continue;
            int moved = Mathf.Min(count, item.MaxStack - stack.Count);
            stack.Count += moved;
            count -= moved;
        }
        for (int i = 0; i < Size && count > 0; i++)
        {
            if (_slots[i] != null)
                continue;
            int moved = Mathf.Min(count, item.MaxStack);
            _slots[i] = new ItemStack(item, moved);
            count -= moved;
        }

        Changed();
        // Picking up your first weapon while holding nothing puts it straight in your hand.
        if (selectedWasEmpty && Selected == null && item is WeaponData)
            SelectFirst(item);
        else if (selectedWasEmpty && Selected != null)
            SelectionChanged();
        return count;
    }

    /// <summary>Removes up to count items with this id. Returns how many were removed.</summary>
    public int Remove(StringName itemId, int count = 1)
    {
        int removed = 0;
        for (int i = Size - 1; i >= 0 && removed < count; i--)
        {
            ItemStack stack = _slots[i];
            if (stack == null || stack.Item.Key != itemId)
                continue;
            int take = Mathf.Min(count - removed, stack.Count);
            stack.Count -= take;
            removed += take;
            if (stack.Count == 0)
                _slots[i] = null;
        }
        if (removed > 0)
        {
            Changed();
            SelectionChanged();
        }
        return removed;
    }

    /// <summary>Takes the stack out of a slot (for equipping armour or dropping).</summary>
    public ItemStack TakeSlot(int index)
    {
        ItemStack stack = GetSlot(index);
        if (stack == null)
            return null;
        _slots[index] = null;
        Changed();
        if (index == SelectedSlot)
            SelectionChanged();
        return stack;
    }

    public int CountOf(StringName itemId)
    {
        int total = 0;
        foreach (ItemStack stack in _slots)
            if (stack != null && stack.Item.Key == itemId)
                total += stack.Count;
        return total;
    }

    public bool Contains(ItemData item) => item != null && CountOf(item.Key) > 0;

    public void Swap(int a, int b)
    {
        if (a < 0 || b < 0 || a >= Size || b >= Size || a == b)
            return;
        (_slots[a], _slots[b]) = (_slots[b], _slots[a]);
        Changed();
        if (a == SelectedSlot || b == SelectedSlot)
            SelectionChanged();
    }

    public void Select(int hotbarIndex)
    {
        hotbarIndex = Mathf.PosMod(hotbarIndex, HotbarSize);
        if (hotbarIndex == SelectedSlot)
            return;
        SelectedSlot = hotbarIndex;
        SelectionChanged();
    }

    /// <summary>Mouse wheel: +1 / -1, wraps around.</summary>
    public void Cycle(int direction) => Select(SelectedSlot + direction);

    public void Clear()
    {
        System.Array.Clear(_slots);
        SelectedSlot = 0;
        Changed();
        SelectionChanged();
    }

    private void SelectFirst(ItemData item)
    {
        for (int i = 0; i < HotbarSize; i++)
        {
            if (_slots[i]?.Item.Key == item.Key)
            {
                SelectedSlot = i;
                break;
            }
        }
        SelectionChanged();
    }

    private static void Changed() => EventBus.Instance?.EmitSignal(EventBus.SignalName.InventoryChanged);

    private void SelectionChanged() =>
        EventBus.Instance?.EmitSignal(EventBus.SignalName.HotbarSelectionChanged, SelectedSlot);
}
