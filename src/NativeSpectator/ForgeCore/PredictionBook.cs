using System;

namespace ForgeCore;

internal sealed class PredictionBook
{
	private struct Entry
	{
		public long Key;

		public float Amount;

		public float Born;

		public bool Open;
	}

	private struct Subject
	{
		public long Key;

		public bool Used;

		public bool HasKnown;

		public bool Seeded;

		public bool KillPredicted;

		public float Known;

		public float Pending;

		public float Touched;

		public ushort Stamp;

		public int Count;

		public byte KnownCount;

		public byte SettledCount;

		public int Expired;
	}

	private struct Shown
	{
		public long Key;

		public float At;

		public bool Used;
	}

	public const int Entries = 256;

	public const int Subjects = 128;

	public const int ShownKills = 16;

	public const float TimeoutSeconds = 3f;

	public const float ShownKillSeconds = 30f;

	private readonly Entry[] _entries = new Entry[256];

	private readonly Subject[] _subjects = new Subject[128];

	private readonly Shown[] _shown = new Shown[16];

	private int _head;

	private int _count;

	private int _nextShown;

	public int Open { get; private set; }

	private int Find(long key)
	{
		for (int i = 0; i < 128; i++)
		{
			if (_subjects[i].Used && _subjects[i].Key == key)
			{
				return i;
			}
		}
		return -1;
	}

	private int Row(long key, float now)
	{
		int num = Find(key);
		if (num >= 0)
		{
			_subjects[num].Touched = now;
			return num;
		}
		int num2 = -1;
		for (int i = 0; i < 128; i++)
		{
			ref Subject reference = ref _subjects[i];
			if (!reference.Used)
			{
				num = i;
				break;
			}
			if (reference.Count == 0 && !reference.KillPredicted && (num2 < 0 || reference.Touched < _subjects[num2].Touched))
			{
				num2 = i;
			}
		}
		if (num < 0)
		{
			num = num2;
		}
		if (num < 0)
		{
			return -1;
		}
		_subjects[num] = new Subject
		{
			Key = key,
			Used = true,
			Touched = now
		};
		return num;
	}

	private bool WasShown(long key, float now, bool take)
	{
		for (int i = 0; i < 16; i++)
		{
			ref Shown reference = ref _shown[i];
			if (reference.Used && reference.Key == key)
			{
				bool flag = now - reference.At <= 30f;
				if (take || !flag)
				{
					reference = default(Shown);
				}
				if (flag)
				{
					return true;
				}
			}
		}
		return false;
	}

	private float Left(int slot)
	{
		ref Subject reference = ref _subjects[slot];
		float num = reference.Pending;
		int num2 = Math.Min((sbyte)(reference.KnownCount - reference.SettledCount) - reference.Expired, reference.Count);
		int num3 = 0;
		int num4 = _head;
		while (num3 < _count && num2 > 0)
		{
			if (_entries[num4].Open && _entries[num4].Key == reference.Key)
			{
				num -= _entries[num4].Amount;
				num2--;
			}
			num3++;
			num4 = (num4 + 1) % 256;
		}
		return Math.Max(0f, reference.Known - Math.Max(0f, num));
	}

	private void DropHead()
	{
		while (_count > 0 && !_entries[_head].Open)
		{
			_head = (_head + 1) % 256;
			_count--;
		}
	}

	public bool Predict(long key, float amount, float seed, float now, out float before, out float predicted, out bool kill)
	{
		amount = Math.Max(0f, amount);
		int num = Row(key, now);
		if (num < 0)
		{
			before = Math.Max(0f, seed);
			predicted = Math.Min(amount, before);
			kill = false;
			return false;
		}
		ref Subject reference = ref _subjects[num];
		if (!reference.HasKnown)
		{
			reference.Known = seed;
			reference.HasKnown = true;
			reference.Seeded = true;
		}
		before = Left(num);
		predicted = Math.Min(amount, before);
		kill = before > 0f && amount >= before && !reference.KillPredicted && !WasShown(key, now, take: false);
		DropHead();
		if (_count == 256)
		{
			kill = false;
			return false;
		}
		if (kill)
		{
			reference.KillPredicted = true;
		}
		_entries[(_head + _count) % 256] = new Entry
		{
			Key = key,
			Amount = predicted,
			Born = now,
			Open = true
		};
		_count++;
		Open++;
		reference.Pending += predicted;
		reference.Count++;
		return true;
	}

	public void Known(long key, float level, ushort stamp, float now, byte settled = 0)
	{
		int num = Row(key, now);
		if (num < 0)
		{
			return;
		}
		ref Subject reference = ref _subjects[num];
		if (!reference.HasKnown || reference.Seeded || (short)(stamp - reference.Stamp) > 0)
		{
			reference.Known = level;
			reference.Stamp = stamp;
			reference.HasKnown = true;
			reference.Seeded = false;
			reference.KnownCount = settled;
			if (reference.Count == 0)
			{
				reference.SettledCount = settled;
				reference.Expired = 0;
			}
		}
	}

	public bool Remaining(long key, out float level)
	{
		int num = Find(key);
		if (num < 0 || !_subjects[num].HasKnown)
		{
			level = 0f;
			return false;
		}
		level = Left(num);
		return true;
	}

	public PredictionClosure Settle(long key, int hits, float amount, bool killed, float left, ushort stamp, float now, byte settled = 0)
	{
		PredictionClosure predictionClosure = default(PredictionClosure);
		predictionClosure.AmountDelta = amount;
		PredictionClosure result = predictionClosure;
		int num = Find(key);
		int num2 = 0;
		if (num >= 0)
		{
			ref Subject reference = ref _subjects[num];
			num2 = Math.Min(Math.Max(0, hits), reference.Expired);
			reference.Expired = ((!killed) ? (reference.Expired - num2) : 0);
			hits -= num2;
		}
		int num3 = 0;
		int num4 = _head;
		while (num3 < _count && (hits > 0 || killed))
		{
			ref Entry reference2 = ref _entries[num4];
			if (reference2.Open && reference2.Key == key)
			{
				reference2.Open = false;
				Open--;
				hits--;
				result.AmountDelta -= reference2.Amount;
			}
			num3++;
			num4 = (num4 + 1) % 256;
		}
		result.Unmatched = num2 + Math.Max(0, hits);
		DropHead();
		if (num >= 0)
		{
			ref Subject reference3 = ref _subjects[num];
			reference3.Pending = 0f;
			reference3.Count = 0;
			int num5 = 0;
			int num6 = _head;
			while (num5 < _count)
			{
				if (_entries[num6].Open && _entries[num6].Key == key)
				{
					reference3.Pending += _entries[num6].Amount;
					reference3.Count++;
				}
				num5++;
				num6 = (num6 + 1) % 256;
			}
			if (reference3.Seeded || !reference3.HasKnown || (short)(stamp - reference3.Stamp) > 0)
			{
				reference3.Known = left;
				reference3.Stamp = stamp;
				reference3.HasKnown = true;
				reference3.Seeded = false;
				reference3.KnownCount = settled;
			}
			if ((sbyte)(settled - reference3.SettledCount) > 0)
			{
				reference3.SettledCount = settled;
			}
			reference3.Touched = now;
		}
		bool flag = num >= 0 && _subjects[num].KillPredicted;
		if (killed)
		{
			bool flag2 = WasShown(key, now, take: true);
			result.KillDelta = ((!flag) ? 1 : 0);
			result.ShowKill = !flag && !flag2;
			if (num >= 0)
			{
				_subjects[num].KillPredicted = false;
			}
		}
		else if (flag && _subjects[num].Count == 0)
		{
			result.KillDelta = -1;
			_subjects[num].KillPredicted = false;
		}
		return result;
	}

	public bool Expire(float now, out long key, out PredictionClosure closure)
	{
		closure = default(PredictionClosure);
		key = 0L;
		DropHead();
		if (_count == 0 || now - _entries[_head].Born < 3f)
		{
			return false;
		}
		ref Entry reference = ref _entries[_head];
		key = reference.Key;
		closure.AmountDelta = 0f - reference.Amount;
		reference.Open = false;
		Open--;
		int num = Find(key);
		if (num >= 0)
		{
			ref Subject reference2 = ref _subjects[num];
			reference2.Pending = Math.Max(0f, reference2.Pending - reference.Amount);
			reference2.Count--;
			reference2.Expired++;
			if (reference2.Count == 0)
			{
				reference2.Pending = 0f;
				if (reference2.KillPredicted)
				{
					reference2.KillPredicted = false;
					closure.KillDelta = -1;
					_shown[_nextShown] = new Shown
					{
						Key = key,
						At = now,
						Used = true
					};
					_nextShown = (_nextShown + 1) % 16;
				}
			}
		}
		DropHead();
		return true;
	}

	public void Forget(long key)
	{
		int num = Find(key);
		if (num >= 0)
		{
			ref Subject reference = ref _subjects[num];
			if (reference.Count == 0 && !reference.KillPredicted)
			{
				reference = default(Subject);
				return;
			}
			reference.HasKnown = (reference.Seeded = false);
			reference.Known = 0f;
			reference.KnownCount = (reference.SettledCount = 0);
			reference.Expired = 0;
		}
	}

	public PredictionClosure Clear()
	{
		PredictionClosure result = default(PredictionClosure);
		int num = 0;
		int num2 = _head;
		while (num < _count)
		{
			if (_entries[num2].Open)
			{
				result.AmountDelta -= _entries[num2].Amount;
			}
			num++;
			num2 = (num2 + 1) % 256;
		}
		for (int i = 0; i < 128; i++)
		{
			if (_subjects[i].Used && _subjects[i].KillPredicted)
			{
				result.KillDelta--;
			}
		}
		Array.Clear(_entries);
		Array.Clear(_subjects);
		Array.Clear(_shown);
		_head = (_count = (_nextShown = 0));
		Open = 0;
		return result;
	}
}
