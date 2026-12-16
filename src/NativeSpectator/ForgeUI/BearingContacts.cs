using System;
using ForgeCore;

namespace ForgeUI;

internal sealed class BearingContacts
{
	private readonly float[] _azimuth;

	private readonly float[] _strength;

	private readonly EnemyAlert[] _state;

	public int Capacity => _azimuth.Length;

	public int Count { get; private set; }

	public BearingContacts(int capacity)
	{
		capacity = Math.Max(1, capacity);
		_azimuth = new float[capacity];
		_strength = new float[capacity];
		_state = new EnemyAlert[capacity];
	}

	public void Begin()
	{
		Count = 0;
	}

	public bool Add(float azimuth, float strength, EnemyAlert state)
	{
		if (Count >= _azimuth.Length || !float.IsFinite(azimuth))
		{
			return false;
		}
		_azimuth[Count] = Bearing.Wrap(azimuth);
		_strength[Count] = Ease.Clamp01(strength);
		_state[Count] = state;
		Count++;
		return true;
	}

	public float Azimuth(int i)
	{
		return _azimuth[i];
	}

	public float Strength(int i)
	{
		return _strength[i];
	}

	public EnemyAlert State(int i)
	{
		return _state[i];
	}

	public int Behind(EnemyAlert state, float halfArc)
	{
		int num = 0;
		for (int i = 0; i < Count; i++)
		{
			if (_state[i] == state && Bearing.Between(_azimuth[i], 180f) <= halfArc)
			{
				num++;
			}
		}
		return num;
	}
}
