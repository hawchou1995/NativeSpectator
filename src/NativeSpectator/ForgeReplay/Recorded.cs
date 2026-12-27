using System;
using System.Collections.Generic;
using HawReplayFoundation;
using Player;
using UnityEngine;

namespace ForgeReplay;

internal static class Recorded
{
	internal const int GearLines = 4;

	internal static readonly InventorySlot[] GearSlots = new InventorySlot[4]
	{
		InventorySlot.GearStandard,
		InventorySlot.GearSpecial,
		InventorySlot.GearMelee,
		InventorySlot.GearClass
	};

	internal const int ToolLine = 3;

	private static readonly Dictionary<string, string[]> Split = new Dictionary<string, string[]>();

	private static readonly SlotHolder[] Holders = new SlotHolder[4];

	private static int _presenceSeen = -1;

	private static readonly IReadOnlyList<PresenceLine> NoLines = Array.Empty<PresenceLine>();

	internal static IReadOnlyList<PresenceLine> Lines
	{
		get
		{
			IReadOnlyList<PresenceLine> readOnlyList = Replayer.Report?.Presence;
			return readOnlyList ?? NoLines;
		}
	}

	internal static int LineIndex(int wield)
	{
		return Array.IndexOf(GearSlots, (InventorySlot)wield);
	}

	internal static string GearLineOf(string loadout, int wield)
	{
		int num = LineIndex(wield);
		if (num >= 0)
		{
			return LineAt(loadout, num);
		}
		return "";
	}

	internal static string OutfitOf(string loadout)
	{
		return LineAt(loadout, 4);
	}

	internal static string LookOf(string loadout)
	{
		return LineAt(loadout, 5);
	}

	private static string LineAt(string loadout, int index)
	{
		if (!Split.TryGetValue(loadout, out string[] value))
		{
			value = (Split[loadout] = Array.ConvertAll(loadout.Split('\n'), (string l) => l.Trim()));
		}
		if (index >= value.Length)
		{
			return "";
		}
		return value[index];
	}

	internal static void Read(uint nowMs, IReadOnlyList<PlayerEntry> recorded)
	{
		int num = ReplayFeed.PresenceUpTo(Lines, nowMs);
		if (num != _presenceSeen)
		{
			_presenceSeen = num;
			for (int i = 0; i < 4; i++)
			{
				Holders[i] = ReplayFeed.Holder(i, nowMs, recorded, Lines, "");
			}
		}
	}

	internal static void Clear()
	{
		_presenceSeen = -1;
		Split.Clear();
	}

	internal static SlotHolder Holder(int slot)
	{
		return Holders[slot & 3];
	}

	internal static string LoadoutOf(int slot)
	{
		return Holders[slot & 3].Loadout ?? "";
	}

	internal static Vector3 Velocity(WorldState state, int entity, uint nowMs)
	{
		ref Pose reference = ref state.Poses[entity];
		if (!reference.Present || !reference.HasNext)
		{
			return Vec.Zero;
		}
		var (x, z) = PuppetMotion.Velocity(reference.X, reference.Z, reference.NextX, reference.NextZ, (float)(reference.NextMs - reference.TimeMs) / 1000f);
		return new Vector3(x, 0f, z);
	}
}
