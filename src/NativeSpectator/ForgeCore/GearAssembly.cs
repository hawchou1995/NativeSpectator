using System;

namespace ForgeCore;

internal static class GearAssembly
{
	public const int MaxSteps = 256;

	public static int Finish(Func<bool> moveNext)
	{
		return Run(moveNext, 256);
	}

	public static int Run(Func<bool> moveNext, int maxSteps)
	{
		for (int i = 0; i < maxSteps; i++)
		{
			if (!moveNext())
			{
				return i;
			}
		}
		return -1;
	}
}
