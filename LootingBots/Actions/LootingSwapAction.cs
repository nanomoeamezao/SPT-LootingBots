using EFT.InventoryLogic;
using LootingBots.Components;
using LootingBots.Utilities.Extensions;
using LootingBots.Utilities.Pool;

namespace LootingBots.Actions;

/// <summary>
/// Swap action to be executed
/// </summary>
/// <inheritdoc/>
public class LootingSwapAction : LootingAction
{
    private static readonly Utilities.Pool.ObjectPool<LootingSwapAction> _pool = new(() => new LootingSwapAction(), a => a.Reset());

    public static LootingSwapAction Rent(
        Item item, Item toSwap, float netWorthDelta = 0f, bool transferItems = false,
        Item armorToStash = null, Item armorToEquip = null
    )
    {
        var swapAction = _pool.Get();
        swapAction.Item = item;
        swapAction.ToSwap = toSwap;
        swapAction.NetWorthDelta = netWorthDelta;
        swapAction.TransferItems = transferItems;

        return swapAction;
    }

    /// <summary>
    /// Item to be swapped with
    /// </summary>
    public Item ToSwap { get; set; }

    /// <summary>
    /// Loot items from thrown item if true
    /// </summary>
    public bool TransferItems { get; set; }

    private Item _armorToStash;
    private Item _armorToEquip;

    public override async Task<bool> ExecuteAsync(LootingTransactionController controller, CancellationToken token = default)
    {
        if (_armorToEquip is not null)
        {
            return await EquipChestAndRigAsync(controller, token);
        }
        if (_armorToStash is not null)
        {
            return await EquipArmoredRigAsync(controller, token);
        }
        return await ReplaceGearAsync(controller, token);
    }

    private async Task<bool> ReplaceGearAsync(LootingTransactionController controller, CancellationToken token)
    {
        bool incomingWasOwned = controller.IsOwnedByBot(Item);
        if (!await controller.ReplaceItemAsync(Item, ToSwap, token: token))
        {
            return false;
        }

        if (!incomingWasOwned && controller.IsOwnedByBot(ToSwap))
        {
            NetWorthDelta += GetValue(ToSwap);
            TransferItems = false;
        }
        return true;
    }

    private async Task<bool> EquipArmoredRigAsync(LootingTransactionController controller, CancellationToken token)
    {
        var original = await controller.StashEquippedItemAsync(_armorToStash, token);
        if (original is null)
        {
            return false;
        }

        try
        {
            if (!await ReplaceGearAsync(controller, token) || !controller.IsEquipped(Item, EquipmentSlot.TacticalVest))
            {
                return false;
            }

            var chestValue = GetValue(_armorToStash);
            if (await DiscardArmorAsync(controller, _armorToStash, Item, EquipmentSlot.TacticalVest, token))
            {
                NetWorthDelta -= chestValue;
            }
            return controller.IsEquipped(Item, EquipmentSlot.TacticalVest);
        }
        finally
        {
            if (!controller.IsEquipped(Item, EquipmentSlot.TacticalVest))
            {
                await controller.RestoreStashedItemAsync(_armorToStash, original, token);
            }
        }
    }

    private async Task<bool> EquipChestAndRigAsync(LootingTransactionController controller, CancellationToken token)
    {
        var original = await controller.StashEquippedItemAsync(ToSwap, token);
        if (original is null)
        {
            return false;
        }

        try
        {
            await controller.TryEquipItemAsync(_armorToEquip, token);
            if (!controller.IsEquipped(_armorToEquip, EquipmentSlot.ArmorVest))
            {
                return false;
            }

            NetWorthDelta = GetValue(_armorToEquip);
            await controller.TryEquipItemAsync(Item, token);
            if (!controller.IsEquipped(Item, EquipmentSlot.TacticalVest))
            {
                TransferItems = false;
                return true;
            }

            NetWorthDelta += GetValue(Item);
            var rigValue = GetValue(ToSwap);
            if (await DiscardArmorAsync(controller, ToSwap, _armorToEquip, EquipmentSlot.ArmorVest, token))
            {
                NetWorthDelta -= rigValue;
            }
            else
            {
                TransferItems = false;
            }
            return controller.IsEquipped(_armorToEquip, EquipmentSlot.ArmorVest);
        }
        finally
        {
            if (!controller.IsEquipped(_armorToEquip, EquipmentSlot.ArmorVest))
            {
                await controller.RestoreStashedItemAsync(ToSwap, original, token);
            }
        }
    }

    private static async Task<bool> DiscardArmorAsync(
        LootingTransactionController controller, Item oldArmor, Item replacement, EquipmentSlot slot, CancellationToken token
    )
    {
        try
        {
            return await controller.ThrowItemAsync(oldArmor, token, requiredOwnedItem: replacement, requiredEquippedSlot: slot);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return false;
        }
    }

    private static float GetValue(Item item) =>
        LootingBots.ItemAppraiser.GetItemPrice(item, null) + item.GetAllGridContainedItemsValue(null);

    public override async Task PostActionsAsync(LootingInventoryController invController, CancellationToken token = default)
    {
        if (!TransferItems)
        {
            return;
        }

        if (ToSwap is Weapon thrownWeapon)
        {
            // If we swapped away our previous weapon, throw away its mags and strip the attachments
            using (DictionaryPool<Item, float>.Get(out var uselessMagazines))
            {
                await invController.ThrowUselessMagsAsync(thrownWeapon, uselessMagazines, token);
            }
            if (LootingBots.CanStripAttachments.Value)
            {
                using (Utilities.Pool.ListPool<Mod>.Get(out var modsToLoot))
                {
                    await invController.StripWeaponAsync(thrownWeapon, modsToLoot, token);
                }
            }
            return;
        }

        // To make space we throw undervalued items in our newly equipped item
        using (DictionaryPool<Item, float>.Get(out var itemsToThrow))
        {
            invController.GetUndervaluedItems(Item, itemsToThrow);
            await invController.ThrowUndervaluedItemsAsync(Item, itemsToThrow, token);
        }

        // Clean up vest of other items
        if (Item is Vest newVest)
        {
            await invController.TransferItemsToBackpackAsync(newVest);
        }

        // Try to pick up any nested items in the old vest,
        // this helps to transfer ammo to the bots active rig
        if (ToSwap is Vest oldVest)
        {
            await invController.LootNestedItemsAsync(oldVest, token);
        }
    }

    public override void Return()
    {
        _pool.Release(this);
    }

    protected override void Reset()
    {
        base.Reset();
        ToSwap = null;
        TransferItems = false;
        _armorToStash = null;
        _armorToEquip = null;
    }
}
