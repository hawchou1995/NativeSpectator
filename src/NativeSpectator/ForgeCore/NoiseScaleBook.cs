using System;
using System.Collections.Generic;

namespace ForgeCore;

internal sealed class NoiseScaleBook
{
	private readonly float[] _factor;

	private readonly Dictionary<int, List<(int Id, float Multiplier)>> _leases = new Dictionary<int, List<(int, float)>>();

	private int _nextId;

	public int Count => _leases.Count;

	public NoiseScaleBook(int playerIdCapacity = 65536)
	{
		_factor = new float[playerIdCapacity];
	}

	public bool Has(int player, int id)
	{
		if (!_leases.TryGetValue(player, out List<(int, float)> value))
		{
			return false;
		}
		foreach (var item in value)
		{
			if (item.Item1 == id)
			{
				return true;
			}
		}
		return false;
	}

	public float Add(int player, float multiplier, out int id)
	{
		if ((uint)player >= (uint)_factor.Length)
		{
			throw new ArgumentOutOfRangeException("player", "No such player ID.");
		}
		if (!(multiplier > 0f) || float.IsInfinity(multiplier))
		{
			throw new ArgumentOutOfRangeException("multiplier", "The multiplier must be above 0.");
		}
		if (!_leases.TryGetValue(player, out List<(int, float)> value))
		{
			value = (_leases[player] = new List<(int, float)>());
		}
		id = ++_nextId;
		value.Add((id, multiplier));
		return _factor[player] = Largest(value);
	}

	public bool Remove(int player, int id)
	{
		if (!Has(player, id))
		{
			return false;
		}
		List<(int, float)> list = _leases[player];
		list.RemoveAll(((int Id, float Multiplier) l) => l.Id == id);
		if (list.Count == 0)
		{
			_leases.Remove(player);
			_factor[player] = 0f;
		}
		else
		{
			_factor[player] = Largest(list);
		}
		return true;
	}

	public void Clear()
	{
		foreach (int key in _leases.Keys)
		{
			_factor[key] = 0f;
		}
		_leases.Clear();
	}

	public float Factor(int player, bool movementNoise)
	{
		if (!movementNoise || (uint)player >= (uint)_factor.Length)
		{
			return 1f;
		}
		float num = _factor[player];
		if (num != 0f)
		{
			return num;
		}
		return 1f;
	}

	private static float Largest(List<(int Id, float Multiplier)> list)
	{
		float num = 0f;
		foreach (var item in list)
		{
			num = Math.Max(num, item.Multiplier);
		}
		return num;
	}
}
