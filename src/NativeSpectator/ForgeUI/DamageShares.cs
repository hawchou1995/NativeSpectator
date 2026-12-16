using System;

namespace ForgeUI;

internal sealed class DamageShares
{
	private readonly float[] _taken;

	public int Layers => _taken.Length;

	public DamageShares(int layers)
	{
		_taken = new float[Math.Max(1, layers)];
	}

	public void Reset()
	{
		Array.Clear(_taken, 0, _taken.Length);
	}

	public void Add(int layer, float amount)
	{
		if ((uint)layer < (uint)_taken.Length && amount > 0f)
		{
			_taken[layer] += amount;
		}
	}

	public float Shown(int layer, float loss)
	{
		if ((uint)layer >= (uint)_taken.Length)
		{
			return 0f;
		}
		float num = 0f;
		float[] taken = _taken;
		foreach (float val in taken)
		{
			num = Math.Max(num, val);
		}
		if (!(num > 0f))
		{
			return 0f;
		}
		return Ease.Clamp01(loss) * _taken[layer] / num;
	}
}
