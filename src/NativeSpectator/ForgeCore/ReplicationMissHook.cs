using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SNetwork;

namespace ForgeCore;

internal static class ReplicationMissHook
{
	[HarmonyPatch(typeof(SNet_Replication), "RecieveBytes")]
	[HarmonyPrefix]
	[HarmonyPriority(0)]
	private static void Received(Il2CppStructArray<byte> bytes, uint size, ulong messagerID)
	{
		ReplicationMisses.Received(bytes, size, messagerID);
	}

	[HarmonyPatch(typeof(SNet_Replication), "AssignReplicatorKey")]
	[HarmonyPostfix]
	private static void Assigned(IReplicator replicator, ushort key, bool isRecall)
	{
		ReplicationMisses.KeyAssigned(replicator, key, isRecall);
	}
}
