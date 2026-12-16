using System;

namespace ForgeUI;

internal sealed class CompassReading
{
	private readonly float[] _x;

	private readonly float[] _y;

	private readonly float[] _z;

	private readonly float[] _r;

	private readonly float[] _g;

	private readonly float[] _b;

	private readonly CompassPointKind[] _kind;

	private readonly bool[] _player;

	private readonly bool[] _mod;

	private readonly int[] _slot;

	private readonly CompassPoint[] _points;

	public int Capacity => _x.Length;

	public int Count { get; private set; }

	public CompassReading(int capacity)
	{
		capacity = Math.Max(1, capacity);
		_x = new float[capacity];
		_y = new float[capacity];
		_z = new float[capacity];
		_r = new float[capacity];
		_g = new float[capacity];
		_b = new float[capacity];
		_kind = new CompassPointKind[capacity];
		_player = new bool[capacity];
		_mod = new bool[capacity];
		_slot = new int[capacity];
		_points = new CompassPoint[capacity];
	}

	public void Begin()
	{
		Count = 0;
	}

	public bool Add(float x, float y, float z, CompassPointKind kind, int slot, bool playerColour, float r, float g, float b, bool mod = false)
	{
		if (Count >= _x.Length || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z))
		{
			return false;
		}
		int num = Count++;
		_x[num] = x;
		_y[num] = y;
		_z[num] = z;
		_kind[num] = kind;
		_slot[num] = slot;
		_player[num] = playerColour;
		_mod[num] = mod;
		if (playerColour || mod)
		{
			_r[num] = r;
			_g[num] = g;
			_b[num] = b;
		}
		else
		{
			_r[num] = 1f;
			_g[num] = 1f;
			_b[num] = 1f;
		}
		return true;
	}

	public void Locate(float eyeX, float eyeY, float eyeZ, float forwardX, float forwardZ)
	{
		for (int i = 0; i < Count; i++)
		{
			float num = _x[i] - eyeX;
			float num2 = _y[i] - eyeY;
			float num3 = _z[i] - eyeZ;
			float azimuth = Bearing.Relative(forwardX, forwardZ, num, num3);
			float distance = MathF.Sqrt(num * num + num2 * num2 + num3 * num3);
			_points[i] = new CompassPoint(_kind[i], azimuth, distance, _slot[i], _player[i], _r[i], _g[i], _b[i], _mod[i]);
		}
	}

	public CompassPoint Get(int index)
	{
		if ((uint)index >= (uint)Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return _points[index];
	}
}
