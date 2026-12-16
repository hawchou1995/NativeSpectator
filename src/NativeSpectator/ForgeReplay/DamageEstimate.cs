using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class DamageEstimate
{
	private readonly record struct Hit(uint TimeMs, int Slot, int Kind, int Wielded, float Base, float Precision, bool Struck = false);

	private sealed class Enemy
	{
		internal ulong Data;

		internal float Full;

		internal float Taken;

		internal bool Died;

		internal readonly List<Hit> Hits = new List<Hit>();
	}

	private readonly DamageData _data;

	private readonly Dictionary<int, Enemy> _open = new Dictionary<int, Enemy>();

	private readonly List<Enemy> _closed = new List<Enemy>();

	private bool _struck;

	private const float BehindFrom = 0.25f;

	private const float BackstabFrom = 0.55f;

	private const int StandardWeaponDamage = 70;

	private const int SpecialWeaponDamage = 71;

	private const int SentryGunDamage = 103;

	private const int SentryLongRange = 104;

	private const int SentryShortRange = 105;

	private const int TripMineDamage = 106;

	private const int MeleeDamage = 200;

	private const int WieldedStandard = 1;

	private const int WieldedSpecial = 2;

	internal int[,] Limbs { get; set; } = new int[2, 3];

	internal Dictionary<int, float>[] Boost { get; set; } = new Dictionary<int, float>[4]
	{
		new Dictionary<int, float>(),
		new Dictionary<int, float>(),
		new Dictionary<int, float>(),
		new Dictionary<int, float>()
	};

	internal List<EstimatedHit> Hits { get; } = new List<EstimatedHit>();

	internal DamageEstimate(DamageData data)
	{
		_data = data;
	}

	private Enemy Of(int entity, ulong data, float full)
	{
		if (!_open.TryGetValue(entity, out Enemy value))
		{
			value = (_open[entity] = new Enemy());
		}
		value.Data = data;
		value.Full = full;
		return value;
	}

	internal void Boosters(PayloadReader read)
	{
		int num = (int)read.U() & 3;
		Dictionary<int, float> dictionary = Boost[num];
		dictionary.Clear();
		ulong num2 = read.U();
		for (ulong num3 = 0uL; num3 < num2; num3++)
		{
			read.U();
			read.U();
			ulong num4 = read.U();
			for (ulong num5 = 0uL; num5 < num4; num5++)
			{
				uint arg = (uint)read.U();
				float num6 = (float)read.S() / 1000f;
				int? num7 = _data.Booster?.Invoke(arg);
				if (num7.HasValue)
				{
					int valueOrDefault = num7.GetValueOrDefault();
					dictionary[valueOrDefault] = dictionary.GetValueOrDefault(valueOrDefault) + num6 - 1f;
				}
			}
		}
	}

	internal static float BackDot(WorldState state, int entity, uint timeMs, float dx, float dy, float dz)
	{
		float num = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
		if (num <= 0f || !state.Place(entity, timeMs, out var _, out var _, out var _, out var qx, out var qy, out var qz, out var qw))
		{
			return -1f;
		}
		return (dx * 2f * (qx * qz + qw * qy) + dy * 2f * (qy * qz - qw * qx) + dz * (1f - 2f * (qx * qx + qy * qy))) / num;
	}

	private static float Behind(float dot)
	{
		return 1f + Math.Clamp(dot + 0.25f, 0f, 1f);
	}

	internal void Shot(uint timeMs, int entity, ulong data, float full, int slot, int wielded, ulong gun, float metres, float backDot)
	{
		GunDamage? gunDamage = _data.Gun(gun);
		if (gunDamage.HasValue)
		{
			GunDamage valueOrDefault = gunDamage.GetValueOrDefault();
			Dictionary<int, float> dictionary = Boost[slot];
			float num = 1f + dictionary.GetValueOrDefault(valueOrDefault.Booster) + dictionary.GetValueOrDefault(wielded switch
			{
				2 => 71,
				1 => 70,
				_ => -1,
			});
			EnemyLimbs? enemyLimbs = _data.Enemy(data);
			float num2 = ((enemyLimbs.HasValue && enemyLimbs.GetValueOrDefault().FromBehind) ? Behind(backDot) : 1f);
			Of(entity, data, full).Hits.Add(new Hit(timeMs, slot, 0, wielded, valueOrDefault.At(metres) * num * num2, valueOrDefault.Precision));
		}
	}

	internal void Swing(uint timeMs, int entity, ulong data, float full, int slot, int wielded, int swing, float held, SwingDamage? weapon, float backDot, bool sleeping, bool struck = false)
	{
		_struck |= struck;
		if (swing > 1 || !weapon.HasValue)
		{
			return;
		}
		SwingDamage valueOrDefault = weapon.GetValueOrDefault();
		float share = ((swing == 0) ? 0f : valueOrDefault.Share(held));
		float num = Lerp(valueOrDefault.Light, valueOrDefault.Charged) * (1f + Boost[slot].GetValueOrDefault(200));
		EnemyLimbs? enemyLimbs = _data.Enemy(data);
		if (enemyLimbs.HasValue && enemyLimbs.GetValueOrDefault().FromBehind)
		{
			num *= Behind(backDot);
			if (backDot > 0.55f)
			{
				num *= Lerp(valueOrDefault.LightBack, valueOrDefault.ChargedBack);
			}
		}
		if (sleeping)
		{
			num *= Lerp(valueOrDefault.LightSleeper, valueOrDefault.ChargedSleeper);
		}
		Of(entity, data, full).Hits.Add(new Hit(timeMs, slot, 1, wielded, num, Lerp(valueOrDefault.LightPrecision, valueOrDefault.ChargedPrecision), struck));
		float Lerp(float light, float charged)
		{
			return light + (charged - light) * share;
		}
	}

	internal void Sentry(uint timeMs, int entity, ulong data, float full, int owner, ulong mode, float metres, float backDot)
	{
		ulong? num = _data.SentryGun?.Invoke(mode);
		if (!num.HasValue)
		{
			return;
		}
		ulong valueOrDefault = num.GetValueOrDefault();
		GunDamage? gunDamage = _data.Gun(valueOrDefault);
		if (!gunDamage.HasValue)
		{
			return;
		}
		GunDamage valueOrDefault2 = gunDamage.GetValueOrDefault();
		Dictionary<int, float> dictionary = Boost[owner];
		float num2 = 1f + dictionary.GetValueOrDefault(103);
		if (metres >= valueOrDefault2.SentryLong && valueOrDefault2.SentryLong > 0f)
		{
			num2 *= 1f + dictionary.GetValueOrDefault(104);
		}
		else if (metres <= valueOrDefault2.SentryShort)
		{
			num2 *= 1f + dictionary.GetValueOrDefault(105);
		}
		float num3;
		if (valueOrDefault2.Piercing)
		{
			EnemyLimbs? enemyLimbs = _data.Enemy(data);
			if (enemyLimbs.HasValue && enemyLimbs.GetValueOrDefault().FromBehind)
			{
				num3 = Behind(backDot);
				goto IL_0102;
			}
		}
		num3 = 1f;
		goto IL_0102;
		IL_0102:
		float num4 = num3;
		Of(entity, data, full).Hits.Add(new Hit(timeMs, owner, 0, -3, valueOrDefault2.At(metres) * num2 * num4, valueOrDefault2.Precision));
	}

	internal void Blast(uint timeMs, int entity, ulong data, float full, int owner, float metres, float near, float far, float most, float least)
	{
		float num = ((far > near) ? Math.Clamp((metres - near) / (far - near), 0f, 1f) : 0f);
		Of(entity, data, full).Hits.Add(new Hit(timeMs, owner, 2, -2, (most + (least - most) * num) * (1f + Boost[owner].GetValueOrDefault(106)), 1f));
	}

	internal void Own(int kind, int limb)
	{
		bool flag = (uint)kind <= 1u;
		if (flag && limb >= 0 && limb <= 2)
		{
			Limbs[kind, limb]++;
		}
	}

	internal void Gone(int entity, float taken, bool died)
	{
		if (_open.Remove(entity, out Enemy value))
		{
			value.Taken = taken;
			value.Died = died;
			_closed.Add(value);
		}
	}

	internal void Forget(int entity)
	{
		_open.Remove(entity);
	}

	private float Multiplier(in Hit hit, ulong data)
	{
		if (hit.Kind <= 1)
		{
			EnemyLimbs? enemyLimbs = _data.Enemy(data);
			if (enemyLimbs.HasValue)
			{
				EnemyLimbs valueOrDefault = enemyLimbs.GetValueOrDefault();
				float num = Limbs[hit.Kind, 0];
				float num2 = Limbs[hit.Kind, 1];
				float num3 = Limbs[hit.Kind, 2];
				float num4 = num + num2 + num3;
				if (num4 != 0f)
				{
					return (num + num2 * Math.Max(1f, valueOrDefault.Weak * hit.Precision) + num3 * valueOrDefault.Armour) / num4;
				}
				return 1f;
			}
		}
		return 1f;
	}

	internal void Finish()
	{
		_closed.AddRange(_open.Values);
		_open.Clear();
		foreach (Enemy item in _closed)
		{
			if (_struck)
			{
				item.Hits.RemoveAll((Hit h) => h.Kind == 1 && !h.Struck);
			}
			float num = ((item.Full > 0f) ? Math.Max(0f, item.Full - item.Taken) : float.MaxValue);
			float num2 = 0f;
			float num3 = 0f;
			bool flag = true;
			foreach (Hit hit3 in item.Hits)
			{
				Hit hit = hit3;
				if (hit.Kind == 0)
				{
					num2 += hit.Base * Multiplier(in hit, item.Data);
				}
				else
				{
					num3 += hit.Base * Multiplier(in hit, item.Data);
				}
				flag &= hit.Slot == item.Hits[0].Slot;
			}
			float num4 = ((item.Died && flag && num2 > 0f && num2 + num3 < num && num < float.MaxValue) ? ((num - num3) / num2) : 1f);
			foreach (Hit hit4 in item.Hits)
			{
				Hit hit2 = hit4;
				float num5 = Math.Min(hit2.Base * Multiplier(in hit2, item.Data) * ((hit2.Kind == 0) ? num4 : 1f), num);
				if (num5 <= 0f)
				{
					break;
				}
				num -= num5;
				Hits.Add(new EstimatedHit(hit2.TimeMs, hit2.Slot, hit2.Kind, hit2.Wielded, num5));
			}
		}
		_closed.Clear();
		Hits.Sort((EstimatedHit a, EstimatedHit b) => a.TimeMs.CompareTo(b.TimeMs));
	}

	internal SwingDamage? MeleeOf(string loadout)
	{
		string[] array = loadout.Split('\n');
		foreach (string text in array)
		{
			int num = text.IndexOf("\"c\":2,\"v\":", StringComparison.Ordinal);
			if (num < 0)
			{
				continue;
			}
			int num2 = num + "\"c\":2,\"v\":".Length;
			int j;
			for (j = num2; j < text.Length && char.IsDigit(text[j]); j++)
			{
			}
			if (uint.TryParse(text.AsSpan(num2, j - num2), out var result))
			{
				SwingDamage? swingDamage = _data.Swing(result);
				if (swingDamage.HasValue)
				{
					return swingDamage.GetValueOrDefault();
				}
			}
		}
		return null;
	}
}
