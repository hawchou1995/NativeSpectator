using System;

namespace ForgeAudio;

internal static class VariantPick
{
	internal static int Next(int count, ref int last, Random random)
	{
		if (count < 2)
		{
			last = 0;
			return 0;
		}
		int num = random.Next(count - 1);
		if (num >= last)
		{
			num++;
		}
		return last = num;
	}
}
