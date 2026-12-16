using UnityEngine;

namespace ForgeUI;

public readonly struct ScreenEffect
{
	internal readonly int Slot;

	internal readonly int Generation;

	public bool Active
	{
		get
		{
			if (Generation > 0)
			{
				return ScreenStack.Live(in this);
			}
			return false;
		}
	}

	internal ScreenEffect(int slot, int generation)
	{
		Slot = slot;
		Generation = generation + 1;
	}

	public void Withdraw()
	{
		if (Generation > 0)
		{
			ScreenStack.Withdraw(in this);
		}
	}

	public bool Set(float strength, Color colour)
	{
		if (Generation > 0)
		{
			return ScreenStack.Set(in this, strength, colour);
		}
		return false;
	}
}
