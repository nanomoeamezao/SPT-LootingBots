using System.Reflection;
using EFT;
using LootingBots.Components;
using LootingBots.Utilities;
using SPTushonka.Reflection.Patching;
using Object = UnityEngine.Object;

namespace LootingBots.Patches;

public class RemoveLootingBrainPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return typeof(BotSpawner).GetMethod(nameof(BotSpawner.BotDied));
    }

    [PatchPrefix]
    private static void PatchPrefix(BotOwner bot)
    {
        RemoveComponents(bot);
    }

    internal static void RemoveComponents(BotOwner bot)
    {
        var player = bot.GetPlayer;
        if (player == null)
        {
            return;
        }

        if (player.TryGetComponent<LootFinder>(out var lootFinder))
        {
            lootFinder.Dispose();
            Object.Destroy(lootFinder);
        }
        if (player.TryGetComponent<LootingBrain>(out var lootingBrain))
        {
            lootingBrain.Dispose();
            Object.Destroy(lootingBrain);
        }
    }
}

public class RemoveLootingBrainOnDisposePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return typeof(BotOwner).GetMethod(nameof(BotOwner.Dispose), [typeof(bool)]);
    }

    [PatchPrefix]
    private static void PatchPrefix(BotOwner __instance)
    {
        RemoveLootingBrainPatch.RemoveComponents(__instance);
    }
}
