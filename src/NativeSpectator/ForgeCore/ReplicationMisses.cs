using System;
using System.Collections.Generic;
using System.Text;
using GTFO.API;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SNetwork;

namespace ForgeCore;

internal static class ReplicationMisses
{
	private const int MaximumAssignmentsWritten = 512;

	private static readonly Dictionary<ushort, int> Misses = new Dictionary<ushort, int>();

	private static readonly Dictionary<ushort, int> Assigned = new Dictionary<ushort, int>();

	private static readonly List<string> InPlay = new List<string>();

	private static Action<string> _write = delegate
	{
	};

	internal static void Start(Action<string> write)
	{
		if (Settings.Bind("HawChow.NativeSpectator.Core", "Diagnostics", "ReplicationMisses", value: false, "Writes which replicator key each of the game's Bad packet lines named. For a multiplayer investigation; leave off otherwise.").Value)
		{
			_write = write;
			Patches.Ensure("Net.ReplicationMisses", typeof(ReplicationMissHook));
			LevelAPI.OnBuildDone += WriteFingerprint;
			LevelAPI.OnLevelCleanup += Flush;
		}
	}

	private static string Range(ushort key)
	{
		if (key < SNet_Replication.DYNAMIC_REPLICATOR_INDEX_START)
		{
			if (key < SNet_Replication.SELFMANAGED_REPLICATOR_INDEX_START)
			{
				return "manager";
			}
			return "self-managed";
		}
		return "dynamic";
	}

	internal static void Received(Il2CppStructArray<byte> bytes, uint size, ulong sender)
	{
		if (size < 3 || bytes.Length < 3)
		{
			return;
		}
		ushort num = (ushort)(bytes[0] | (bytes[1] << 8));
		Il2CppReferenceArray<IReplicator> s_replicatorSlots = SNet_Replication.s_replicatorSlots;
		if (s_replicatorSlots != null && (num >= s_replicatorSlots.Length || s_replicatorSlots[num] == null))
		{
			Misses.TryGetValue(num, out var value);
			Misses[num] = value + 1;
			if (value == 0)
			{
				Assigned.TryGetValue(num, out var value2);
				Action<string> write = _write;
				string[] obj = new string[14]
				{
					"replication.miss key=",
					num.ToString(),
					" range=",
					Range(num),
					" packet=",
					bytes[2].ToString(),
					" size=",
					size.ToString(),
					" from-master=",
					null,
					null,
					null,
					null,
					null
				};
				SNet_Player master = SNet.Master;
				obj[9] = ((object)master != null && master.Lookup == sender).ToString();
				obj[10] = " assigned-here=";
				obj[11] = value2.ToString();
				obj[12] = " state=";
				obj[13] = GameStateManager.CurrentStateName.ToString();
				write(string.Concat(obj));
			}
		}
	}

	internal static void KeyAssigned(IReplicator replicator, ushort key, bool isRecall)
	{
		Assigned.TryGetValue(key, out var value);
		Assigned[key] = value + 1;
		if (GameStateManager.CurrentStateName == eGameStateName.InLevel && InPlay.Count < 512)
		{
			InPlay.Add(key + ":" + replicator.Type.ToString() + ":" + replicator.name + (isRecall ? ":recall" : ""));
		}
	}

	private static void WriteFingerprint()
	{
		Il2CppReferenceArray<IReplicator> s_replicatorSlots = SNet_Replication.s_replicatorSlots;
		if (s_replicatorSlots == null)
		{
			return;
		}
		uint hash = 2166136261u;
		int num = 0;
		for (int i = 0; i < s_replicatorSlots.Length; i++)
		{
			IReplicator replicator = s_replicatorSlots[i];
			if (replicator != null)
			{
				num++;
				hash = Fnv.MixUtf8(Fnv.Mix32(hash, i), replicator.Type.ToString() + ":" + replicator.name);
			}
		}
		_write("replication.build-fingerprint slots=" + num + " hash=" + hash.ToString("x8") + " next-manager=" + SNet_Replication.s_highestSlotUsed_Manager + " next-self-managed=" + SNet_Replication.s_highestSlotUsed_SelfManaged + " next-dynamic=" + SNet_Replication.s_highestSlotUsed_Dynamic);
	}

	private static void Flush()
	{
		StringBuilder stringBuilder = new StringBuilder("replication.level-summary misses=");
		foreach (var (value, value2) in Misses)
		{
			stringBuilder.Append(value).Append('x').Append(value2)
				.Append(',');
		}
		stringBuilder.Append(" assigned-in-play=").Append(string.Join(",", InPlay));
		_write(stringBuilder.ToString());
		Misses.Clear();
		Assigned.Clear();
		InPlay.Clear();
	}
}
