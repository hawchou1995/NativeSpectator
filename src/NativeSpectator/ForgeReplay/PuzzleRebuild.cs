using System.Collections.Generic;

namespace ForgeReplay;

internal static class PuzzleRebuild
{
	internal readonly record struct Step(ushort Kind, ulong Key, byte[]? Payload);

	internal static bool Owns(ushort kind)
	{
		if (kind == 21 || kind == 82)
		{
			return true;
		}
		return false;
	}

	internal static List<Step> Steps(IEnumerable<(ushort Kind, ulong Key)> touched, WorldState state)
	{
		List<Step> list = new List<Step>();
		List<ulong> list2 = new List<ulong>();
		List<ulong> list3 = new List<ulong>();
		foreach (var (num, item) in touched)
		{
			switch (num)
			{
			case 82:
				list2.Add(item);
				break;
			case 21:
				list3.Add(item);
				break;
			}
		}
		foreach (ulong item2 in list2)
		{
			list.Add(new Step(82, item2, null));
		}
		foreach (ulong item3 in list3)
		{
			list.Add(new Step(21, item3, null));
		}
		StateKey key;
		byte[] value;
		foreach (KeyValuePair<StateKey, byte[]> extra in state.Extras)
		{
			extra.Deconstruct(out key, out value);
			StateKey stateKey = key;
			byte[] payload = value;
			if (stateKey.Kind == 82)
			{
				list.Add(new Step(stateKey.Kind, stateKey.Key, payload));
			}
		}
		foreach (KeyValuePair<StateKey, byte[]> @object in state.Objects)
		{
			@object.Deconstruct(out key, out value);
			StateKey stateKey2 = key;
			byte[] payload2 = value;
			if (stateKey2.Kind == 21)
			{
				list.Add(new Step(stateKey2.Kind, stateKey2.Key, payload2));
			}
		}
		foreach (ulong item4 in list3)
		{
			if (!state.Objects.ContainsKey((Kind: (ushort)21, Key: item4)))
			{
				list.Add(new Step(21, item4, null));
			}
		}
		return list;
	}
}
