using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.InventoryLogic;
#if FIKA
using System.Runtime.CompilerServices;
using Fika.Core.Main.Players;
using Fika.Core.Main.Utils;
using Fika.Core.Networking.LiteNetLib;
using Fika.Core.Networking.Packets.Player;
using Version = SemanticVersioning.Version;
#endif

namespace LootingBots.Utilities;

public static class FikaHandler
{
    public static bool IsPresent { get; private set; }
    public static bool CanUseInterop { get; private set; }

    public static void Init()
    {
        IsPresent = IL2CPPChainloader.Instance.Plugins.TryGetValue("com.fika.core", out var pluginInfo);
#if FIKA
        if (IsPresent && pluginInfo!.Metadata.Version >= new Version(3, 0, 0))
        {
            LootingBots.LootLog.LogInfo("Initializing Fika compatibility");

            CanUseInterop = true;
        }
#endif
        if (IsPresent && !CanUseInterop)
        {
            LootingBots.LootLog.LogWarning("Fika ammo sync unavailable. Build Looting Bots with FikaCorePath and use Fika 3.0.0 or later.");
        }
    }

    public static void TrySendAmmoAddedPacket(Player player, Item item)
    {
#if FIKA
        if (CanUseInterop)
        {
            SendItemAddedPacket(player, item);
        }
#endif
    }

#if FIKA
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SendItemAddedPacket(Player player, Item item)
    {
        if (player is not FikaBot fikaBot)
        {
            return;
        }

        var packet = new SpawnItemInInventoryPacket
        {
            NetId = fikaBot.NetId,
            ItemId = item.Id,
            TemplateId = item.TemplateId,
            Amount = item.StackObjectsCount,
            ItemAddress = item.Parent,
        };
        FikaGlobals.NetworkManager.SendData(ref packet, DeliveryMethod.ReliableOrdered);
    }
#endif
}
