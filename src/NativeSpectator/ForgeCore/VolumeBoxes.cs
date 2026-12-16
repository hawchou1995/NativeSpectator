using System;

namespace ForgeCore;

internal sealed class VolumeBoxes
{
	private VolumeBox[] _real = Array.Empty<VolumeBox>();

	private VolumeBox[] _live = Array.Empty<VolumeBox>();

	private bool[] _ready = Array.Empty<bool>();

	public int Count => _real.Length;

	public int Add(VolumeBox box)
	{
		VolumeBox[] real = _real;
		int num = 0;
		VolumeBox[] array = new VolumeBox[1 + real.Length];
		VolumeBox[] array2 = real;
		foreach (VolumeBox volumeBox in array2)
		{
			array[num] = volumeBox;
			num++;
		}
		array[num] = box;
		num++;
		_real = array;
		array = _live;
		num = 0;
		real = new VolumeBox[1 + array.Length];
		array2 = array;
		foreach (VolumeBox volumeBox in array2)
		{
			real[num] = volumeBox;
			num++;
		}
		real[num] = new VolumeBox(-1, 0f, 0f, 0f, 0f, 0f, 0f);
		num++;
		_live = real;
		bool[] ready = _ready;
		num = 0;
		bool[] array3 = new bool[1 + ready.Length];
		bool[] array4 = ready;
		foreach (bool flag in array4)
		{
			array3[num] = flag;
			num++;
		}
		array3[num] = false;
		num++;
		_ready = array3;
		return _real.Length - 1;
	}

	public void Replace(int index, VolumeBox box)
	{
		_real[index] = box;
		if (_ready[index])
		{
			_live[index] = box;
		}
	}

	public int Choose<TState>(TState state, Func<TState, int, bool> exists, int dimension, float x, float y, float z)
	{
		for (int i = 0; i < _ready.Length; i++)
		{
			if (!_ready[i] && exists(state, i))
			{
				_ready[i] = true;
				_live[i] = _real[i];
			}
		}
		return VolumePick.Choose(_live, dimension, x, y, z);
	}
}
