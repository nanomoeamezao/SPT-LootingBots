# Looting Bots 2.0.0 for SPT 5

OpenAI Codex adapted [ozen-m’s initial SPT 5 update](https://github.com/ozen-m/SPT-LootingBots/tree/1f293acb2ff923918fa95ec5026fce745ffcfcdc) of Skwizzy’s Looting Bots for **SPT 5.0.0 and EFT 48982**. See the [solo port diff](https://github.com/nanomoeamezao/SPT-LootingBots/commit/0ea032517dd795c1cc895734946c06fea42cfb2a) and [build instructions](README.md#build-for-spt-50).

The fork incorporates Orthrus88’s [build and packaging fixes](https://github.com/ozen-m/SPT-LootingBots/pull/5) and gaogao-gao’s fixes for [items that lost their owner](https://github.com/ozen-m/SPT-LootingBots/pull/6), [weapon slot updates](https://github.com/ozen-m/SPT-LootingBots/pull/7) and [grenade refreshes](https://github.com/ozen-m/SPT-LootingBots/pull/8).

## What changed in the solo port

- **Finding loot.** The [scanner](LootingBots/Components/LootFinder.cs) reads Unity’s native collider results, sorts valid hits by distance and checks each interactable once. It resolves loose items, containers and corpses through IL2CPP. It skips stale targets and returns the scan slot even if an operation fails or gets cancelled.
- **Picking up items.** The [inventory controller](LootingBots/Components/LootingInventoryController.cs) rechecks ownership and reachability after search delays. A loose pickup needs a transfer or stack merge before the bot plays the pickup animation. Failed attempts get a cooldown that can end early if the item changes or the bot gains space.
- **Swapping equipment.** The [transaction controller](LootingBots/Components/LootingTransactionController.cs) checks that the bot can store its old gear before replacing it. Armor and rig swaps check the equipped replacement before discarding protection. If a replacement fails, the bot attempts to restore the previous item when the transaction is still valid. Net loot value accounts for retained gear.
- **Questing Bots integration.** A forced scan returns failure when looting is disabled. A temporary ban interrupts scans and active looting while allowing spawn inventory cleanup to finish. The [looting brain](LootingBots/Components/LootingBrain.cs) distinguishes cancellation from timeout. Death and disposal release claims, stop work and clear per-bot state.
- **Build and configuration.** The .NET 10 solo build produces separate client and server DLLs without a Fika dependency. The server reads configuration without rewriting it on startup and tolerates missing loot weight tables.

## Server settings that affect players

`PmcSpawnWithLoot` and `ScavSpawnWithLoot` independently control generated starting loot. Disabling PMC starting loot also suppresses spare weapons in PMC backpacks. In-raid looting has separate F12 settings.

**Discard limits are disabled server-wide, including for human players.** The [server mod](LootingBots.Server/PostLoad.cs) preserves insurance restrictions for items with a nonnegative discard limit, with explicit insurance exceptions. Both rules stay active regardless of the starting-loot switches. Separate server tests covered all four switch combinations.

## How the port was tested

OpenAI Codex created [SPT Raid Tools](https://github.com/nanomoeamezao/SPT-Raid-Tools). An adapted Raid Driver ran two raids per client launch and placed eligible bots near existing loot in controlled Factory trials. Raid Observer verified the two worlds and their cleanup. Additional mod-specific probes compared native inventory ownership before and after each attempt and tracked reservations. These probes are separate from the published base tools.

Tests ran with Questing Bots 1.2.0, SAIN 4.5.1, BigBrain 2.0.0 and Waypoints 1.9.0.

- **Final Factory build.** All five accepted force requests led to forced scans. The observer confirmed four loose-item acquisitions across two raids, including two by the same PMC. Both raids ended with zero pending loot tasks and zero reservations. No inventory setup timeout appeared. EFT logged two missing weapon utility animation events in the first raid.
- **Earlier Interchange build.** Four loose-item transfers and one container transfer were confirmed. At early exit, two attempts were still open in the first raid and three in the second. Both raids released all reservations. These runs preceded the spawn inventory cleanup fix.

**Limits.** The short software-rendered runs did not verify a corpse pickup, simultaneous claims on one item, a live armor swap, firing a newly acquired weapon or using a newly acquired grenade. Standalone play and Fika remain unverified.
