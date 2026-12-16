using System;

namespace ForgeCore;

internal static class VolumePick
{
	public static int Choose(ReadOnlySpan<VolumeBox> boxes, int dimension, float x, float y, float z)
	{
		int num = -1;
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		int result = -1;
		float num4 = float.MaxValue;
		int num5 = 0;
		for (int i = 0; i < boxes.Length; i++)
		{
			ref readonly VolumeBox reference = ref boxes[i];
			if (reference.Dimension != dimension || !reference.ContainsXz(x, z))
			{
				continue;
			}
			num5++;
			if (reference.ContainsY(y))
			{
				float num6 = Math.Abs(y - (reference.MinY + reference.MaxY) * 0.5f);
				float size = reference.Size;
				if (size < num2 || (size == num2 && num6 < num3))
				{
					num2 = size;
					num3 = num6;
					num = i;
				}
			}
			float num7 = reference.GapY(y);
			if (num7 < num4)
			{
				num4 = num7;
				result = i;
			}
		}
		if (num >= 0)
		{
			return num;
		}
		if (num5 < 2)
		{
			return -1;
		}
		return result;
	}
}
