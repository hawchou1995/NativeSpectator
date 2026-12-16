using HarmonyLib;

namespace ForgeCore;

internal static class ItemSpawnHook
{
	internal static void Start()
	{
		Patches.Ensure("Items.Spawned", typeof(ItemSpawnHook));
	}

	[HarmonyPatch(typeof(ItemReplicationManager), "OnItemSpawn")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void SpawnPostfix(pItemSpawnData __0, ItemReplicator __1)
	{
		Items.RaiseSpawned(__0, __1);
	}
}
