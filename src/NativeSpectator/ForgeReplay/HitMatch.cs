using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class HitMatch
{
	private sealed class Watched
	{
		internal uint Ms;

		internal uint From;

		internal uint To;

		internal int Slot;

		internal int Kind;

		internal float Held;

		internal float Reach;

		internal bool Multiple;

		internal readonly List<int> Enemies = new List<int>();
	}

	internal const float Reach = 2.5f;

	internal const float SwingBody = 0.5f;

	internal const float SwingReach = 3f;

	private const uint SwingMs = 400u;

	internal const float SentryBody = 1.5f;

	internal const float SentryCone = 0.966f;

	internal const float SentryRange = 40f;

	internal const int SentryKind = 3;

	internal const uint WindowMs = 1500u;

	private readonly List<(uint TimeMs, int Entity, int Slot, int Kind)> _hits = new List<(uint, int, int, int)>();

	private readonly int _recorder;

	private readonly List<Watched> _swings = new List<Watched>();

	internal readonly int[] KindOf = new int[4];

	private readonly uint[] _charging = new uint[4];

	private readonly bool[] _chargingNow = new bool[4];

	private readonly (uint Ms, int Kind, float Held)[] _lastSwing = new(uint, int, float)[4];

	private bool _struck;

	internal HitMatch(int recorderSlot)
	{
		_recorder = recorderSlot;
	}

	internal void Hit(uint timeMs, int entity, int slot, int kind)
	{
		_hits.RemoveAll(((uint TimeMs, int Entity, int Slot, int Kind) h) => h.TimeMs + 1500 < timeMs);
		_hits.Add((timeMs, entity, slot & 3, kind));
	}

	internal int Shot(uint timeMs, PayloadReader read, WorldState state)
	{
		int num = (int)read.U() & 3;
		read.U();
		read.Pos();
		var (px, py, pz) = read.Pos();
		if (num == _recorder || read.U() != 1 || read.U() != 2)
		{
			return -1;
		}
		int num2 = Nearest(state, timeMs, px, py, pz, 2.5f);
		if (num2 >= 0)
		{
			Hit(timeMs, num2, num, 0);
		}
		return num2;
	}

	internal void Charge(uint timeMs, int slot, bool charging)
	{
		bool flag = _chargingNow[slot];
		_chargingNow[slot] = charging;
		if (!(!charging || flag))
		{
			_charging[slot] = timeMs;
			_swings.RemoveAll((Watched s) => s.Slot == slot && s.Kind == 0);
		}
	}

	internal void Swung(uint timeMs, int slot, int kind, SwingDamage? weapon)
	{
		if (slot == _recorder || kind > 1)
		{
			return;
		}
		_lastSwing[slot] = (Ms: timeMs, Kind: kind, Held: (kind == 1 && _charging[slot] != 0) ? ((float)(timeMs - _charging[slot]) / 1000f) : float.MaxValue);
		if (_struck)
		{
			return;
		}
		float num;
		float num2;
		if (weapon.HasValue)
		{
			SwingDamage valueOrDefault = weapon.GetValueOrDefault();
			if (kind != 0)
			{
				float chargedFrom = valueOrDefault.ChargedFrom;
				float chargedTo = valueOrDefault.ChargedTo;
				num = chargedTo;
				num2 = chargedFrom;
			}
			else
			{
				float lightFrom = valueOrDefault.LightFrom;
				float chargedTo = valueOrDefault.LightTo;
				num = chargedTo;
				num2 = lightFrom;
			}
		}
		else
		{
			float chargedTo = 0.4f;
			num = chargedTo;
			num2 = 0f;
		}
		_swings.Add(new Watched
		{
			Ms = timeMs,
			From = timeMs + (uint)(num2 * 1000f),
			To = timeMs + (uint)(num * 1000f),
			Slot = slot,
			Kind = kind,
			Held = ((kind == 1 && _charging[slot] != 0) ? ((float)(timeMs - _charging[slot]) / 1000f) : float.MaxValue),
			Reach = ((!weapon.HasValue) ? 3f : (weapon.GetValueOrDefault().Reach + 0.5f)),
			Multiple = (weapon?.Multiple ?? false)
		});
	}

	internal void Watch(uint timeMs, WorldState state, Action<uint, uint, int, int, float, int> landed)
	{
		if (_struck)
		{
			_swings.Clear();
			return;
		}
		for (int num = _swings.Count - 1; num >= 0; num--)
		{
			Watched watched = _swings[num];
			if (timeMs >= watched.From && timeMs <= watched.To && state.Place(watched.Slot, timeMs, out var x, out var y, out var z, out var qx, out var qy, out var qz, out var qw))
			{
				int num2 = InFront(state, timeMs, x, y, z, 2f * (qx * qz + qw * qy), 1f - 2f * (qx * qx + qy * qy), watched.Reach, watched.Enemies);
				if (num2 >= 0)
				{
					Hit(timeMs, num2, watched.Slot, 1);
					watched.Enemies.Add(num2);
					landed(watched.Ms, timeMs, watched.Slot, watched.Kind, watched.Held, num2);
					if (!watched.Multiple)
					{
						watched.To = 0u;
					}
				}
			}
			if (timeMs >= watched.To)
			{
				_swings.RemoveAt(num);
			}
		}
	}

	internal int Struck(uint timeMs, int slot, float x, float y, float z, WorldState state, out int kind, out float held)
	{
		kind = 0;
		held = 0f;
		if (slot == _recorder)
		{
			return -1;
		}
		int num = Nearest(state, timeMs, x, y, z, 2.5f);
		if (num < 0)
		{
			return -1;
		}
		(uint, int, float) tuple = _lastSwing[slot];
		if (tuple.Item1 != 0 && timeMs - tuple.Item1 <= 1500)
		{
			kind = tuple.Item2;
			held = tuple.Item3;
		}
		else if (_chargingNow[slot])
		{
			kind = 1;
			held = (float)(timeMs - _charging[slot]) / 1000f;
		}
		_struck = true;
		Hit(timeMs, num, slot, 1);
		return num;
	}

	internal int Sentry(uint timeMs, int owner, float x, float y, float z, float ax, float ay, float az, WorldState state, out float metres)
	{
		int num = -1;
		metres = float.MaxValue;
		foreach (int key in state.Enemies.Keys)
		{
			if (!state.Place(key, timeMs, out var x2, out var y2, out var z2, out var _, out var _, out var _, out var _))
			{
				continue;
			}
			float num2 = x2 - x;
			float num3 = y2 - y;
			float num4 = z2 - z;
			float num5 = num2 * ax + num3 * ay + num4 * az;
			if (!(num5 < 0f) && !(num5 >= metres) && !(num5 > 40f))
			{
				float num6 = num2 - ax * num5;
				float num7 = num3 - ay * num5;
				float num8 = num4 - az * num5;
				float num9 = num6 * num6 + num7 * num7 + num8 * num8;
				float num10 = MathF.Sqrt(num2 * num2 + num3 * num3 + num4 * num4);
				if (num9 <= 2.25f || num5 >= 0.966f * num10)
				{
					metres = num5;
					num = key;
				}
			}
		}
		if (num >= 0)
		{
			Hit(timeMs, num, owner, 3);
		}
		return num;
	}

	private static int InFront(WorldState state, uint timeMs, float px, float py, float pz, float fx, float fz, float reach, List<int> done)
	{
		int result = -1;
		float num = reach * reach;
		foreach (int key in state.Enemies.Keys)
		{
			if (!done.Contains(key) && state.Place(key, timeMs, out var x, out var y, out var z, out var _, out var _, out var _, out var _))
			{
				float num2 = x - px;
				float num3 = y - py;
				float num4 = z - pz;
				float num5 = num2 * num2 + num4 * num4;
				if (num5 <= num && num3 * num3 <= reach * reach && num2 * fx + num4 * fz >= 0f)
				{
					num = num5;
					result = key;
				}
			}
		}
		return result;
	}

	private static int Nearest(WorldState state, uint timeMs, float px, float py, float pz, float reach)
	{
		int result = -1;
		float num = reach * reach;
		foreach (int key in state.Enemies.Keys)
		{
			if (state.Place(key, timeMs, out var x, out var y, out var z, out var _, out var _, out var _, out var _))
			{
				float num2 = x - px;
				float num3 = y - py;
				float num4 = z - pz;
				float num5 = num2 * num2 + num3 * num3 + num4 * num4;
				if (num5 <= num)
				{
					num = num5;
					result = key;
				}
			}
		}
		return result;
	}

	internal int Match(uint timeMs, int entity, int[] counts, out int last, out int lastKind)
	{
		Array.Clear(counts);
		last = -1;
		lastKind = 0;
		int num = 0;
		uint num2 = 0u;
		Span<uint> span = stackalloc uint[4];
		foreach (var hit in _hits)
		{
			if (hit.Entity == entity && hit.TimeMs <= timeMs && hit.TimeMs + 1500 >= timeMs)
			{
				if (counts[hit.Slot]++ == 0)
				{
					num++;
				}
				if (hit.TimeMs >= span[hit.Slot])
				{
					span[hit.Slot] = hit.TimeMs;
					KindOf[hit.Slot] = hit.Kind;
				}
				if (last < 0 || hit.TimeMs >= num2)
				{
					(num2, _, last, lastKind) = hit;
				}
			}
		}
		return num;
	}

	internal void Forget(int entity)
	{
		_hits.RemoveAll(((uint TimeMs, int Entity, int Slot, int Kind) h) => h.Entity == entity);
	}
}
