using System;

namespace ForgeUI;

internal sealed class FloatingNumbers
{
	public struct Number
	{
		public long Key;

		public bool Used;

		public float Amount;

		public float Born;

		public float Last;

		public HitKind Kind;

		public float X;

		public float Y;

		public float Z;

		public bool World;
	}

	public const int Limit = 32;

	private readonly Number[] _numbers;

	public int Capacity => _numbers.Length;

	public float MergeSeconds { get; set; } = 0.45f;

	public float Seconds { get; set; } = 0.8f;

	public ref readonly Number this[int slot] => ref _numbers[slot];

	public FloatingNumbers(int capacity)
	{
		_numbers = new Number[Math.Clamp(capacity, 1, 32)];
	}

	public int Add(long key, float now, float amount, HitKind kind, float x, float y, float z, bool world)
	{
		if (key != 0L)
		{
			for (int i = 0; i < _numbers.Length; i++)
			{
				ref Number reference = ref _numbers[i];
				if (reference.Used && reference.Key == key && !(now - reference.Last > MergeSeconds))
				{
					reference.Amount += amount;
					reference.Last = now;
					if ((int)kind > (int)reference.Kind)
					{
						reference.Kind = kind;
					}
					return i;
				}
			}
		}
		int num = -1;
		for (int j = 0; j < _numbers.Length; j++)
		{
			if (num >= 0)
			{
				break;
			}
			if (!_numbers[j].Used)
			{
				num = j;
			}
		}
		if (num < 0)
		{
			num = 0;
			for (int k = 1; k < _numbers.Length; k++)
			{
				if (_numbers[k].Born < _numbers[num].Born)
				{
					num = k;
				}
			}
		}
		_numbers[num] = new Number
		{
			Key = key,
			Used = true,
			Amount = amount,
			Born = now,
			Last = now,
			Kind = kind,
			X = x,
			Y = y,
			Z = z,
			World = world
		};
		return num;
	}

	public bool Adjust(long key, float delta, HitKind kind)
	{
		int num = -1;
		for (int i = 0; i < _numbers.Length; i++)
		{
			if (_numbers[i].Used && _numbers[i].Key == key && (num < 0 || _numbers[i].Last > _numbers[num].Last))
			{
				num = i;
			}
		}
		if (key == 0L || num < 0)
		{
			return false;
		}
		ref Number reference = ref _numbers[num];
		reference.Amount += delta;
		if ((int)kind > (int)reference.Kind)
		{
			reference.Kind = kind;
		}
		if (reference.Amount < 0.05f)
		{
			reference = default(Number);
		}
		return true;
	}

	public void Tick(float now)
	{
		for (int i = 0; i < _numbers.Length; i++)
		{
			if (_numbers[i].Used && now - _numbers[i].Last > Seconds)
			{
				_numbers[i] = default(Number);
			}
		}
	}

	public void Motion(in Number n, float now, out float rise, out float fade)
	{
		rise = Ease.OutCubic(Ease.Clamp01((now - n.Born) / Seconds));
		fade = Ease.Clamp01((now - n.Last) / Seconds);
	}

	public void Clear()
	{
		Array.Clear(_numbers);
	}
}
