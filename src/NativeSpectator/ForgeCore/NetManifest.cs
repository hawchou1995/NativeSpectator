using System;
using System.Collections.Generic;
using System.Linq;

namespace ForgeCore;

public sealed class NetManifest
{
	private const int EntryBytes = 12;

	private readonly NetLobbyValue _value;

	private readonly ModLog _log;

	private readonly string _modId;

	private Dictionary<uint, ulong> _own = new Dictionary<uint, ulong>();

	private readonly Dictionary<ulong, Dictionary<uint, ulong>> _theirs = new Dictionary<ulong, Dictionary<uint, ulong>>();

	public event Action<ulong>? Changed;

	internal NetManifest(NetLobbyValue value, string modId, ModLog log)
	{
		_value = value;
		_modId = modId;
		_log = log;
		value.Changed += Received;
	}

	public void Set(IEnumerable<(uint Id, ulong Hash)> entries)
	{
		Dictionary<uint, ulong> dictionary = new Dictionary<uint, ulong>();
		foreach (var (key, value) in entries)
		{
			if (!dictionary.TryAdd(key, value))
			{
				throw new ArgumentException(_modId + " lists content " + key + " twice.", "entries");
			}
		}
		_own = dictionary;
		byte[] array = new byte[dictionary.Count * 12];
		int num = 0;
		foreach (KeyValuePair<uint, ulong> item in dictionary.OrderBy((KeyValuePair<uint, ulong> p) => p.Key))
		{
			BitConverter.TryWriteBytes(array.AsSpan(num), item.Key);
			BitConverter.TryWriteBytes(array.AsSpan(num + 4), item.Value);
			num += 12;
		}
		_value.Set(array);
		foreach (ulong item2 in _theirs.Keys.ToList())
		{
			Raise(item2);
		}
	}

	public bool Known(ulong player)
	{
		return _theirs.ContainsKey(player);
	}

	public ContentMatch Match(ulong player, uint id)
	{
		if (!_theirs.TryGetValue(player, out Dictionary<uint, ulong> value))
		{
			return ContentMatch.Unknown;
		}
		ulong value2;
		bool flag = _own.TryGetValue(id, out value2);
		ulong value3;
		bool flag2 = value.TryGetValue(id, out value3);
		if (flag && flag2)
		{
			if (value2 != value3)
			{
				return ContentMatch.Mismatched;
			}
			return ContentMatch.Shared;
		}
		if (!flag)
		{
			if (!flag2)
			{
				return ContentMatch.Unknown;
			}
			return ContentMatch.OnlyThere;
		}
		return ContentMatch.OnlyHere;
	}

	public bool Usable(ulong player, uint id)
	{
		return Match(player, id) == ContentMatch.Shared;
	}

	public ContentDifferences? Differences(ulong player)
	{
		if (!_theirs.TryGetValue(player, out Dictionary<uint, ulong> value))
		{
			return null;
		}
		List<uint> list = new List<uint>();
		List<uint> list2 = new List<uint>();
		foreach (KeyValuePair<uint, ulong> item in _own)
		{
			if (!value.TryGetValue(item.Key, out var value2))
			{
				list.Add(item.Key);
			}
			else if (value2 != item.Value)
			{
				list2.Add(item.Key);
			}
		}
		List<uint> list3 = value.Keys.Where((uint id) => !_own.ContainsKey(id)).ToList();
		list.Sort();
		list3.Sort();
		list2.Sort();
		return new ContentDifferences(list, list3, list2);
	}

	private void Received(ulong player)
	{
		if (!_value.TryGet(player, out byte[] value))
		{
			if (_theirs.Remove(player))
			{
				Raise(player);
			}
			return;
		}
		Dictionary<uint, ulong> dictionary = Parse(value);
		if (dictionary == null)
		{
			Net.Drop("net-manifest-malformed");
			_log.ErrorOnce("net-manifest-malformed", "Player " + player + " sent a malformed " + _modId + " content list (" + value.Length + " bytes); it was ignored.");
			if (_theirs.Remove(player))
			{
				Raise(player);
			}
		}
		else
		{
			_theirs[player] = dictionary;
			Raise(player);
		}
	}

	private static Dictionary<uint, ulong>? Parse(byte[] data)
	{
		if (data.Length % 12 != 0)
		{
			return null;
		}
		Dictionary<uint, ulong> dictionary = new Dictionary<uint, ulong>(data.Length / 12);
		for (int i = 0; i < data.Length; i += 12)
		{
			if (!dictionary.TryAdd(BitConverter.ToUInt32(data, i), BitConverter.ToUInt64(data, i + 4)))
			{
				return null;
			}
		}
		return dictionary;
	}

	private void Raise(ulong player)
	{
		try
		{
			this.Changed?.Invoke(player);
		}
		catch (Exception ex)
		{
			_log.ErrorOnce("core-content-list-handler-failed", "A " + _modId + " content list handler failed: " + ex);
		}
	}
}
