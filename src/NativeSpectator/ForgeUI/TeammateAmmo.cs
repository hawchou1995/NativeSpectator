namespace ForgeUI;

internal static class TeammateAmmo
{
	public static float Rel(float stdInPack, float stdMax, float spcInPack, float spcMax)
	{
		bool flag = spcMax > 0f;
		float num = stdMax + (flag ? spcMax : 0f);
		if (!(num > 0f))
		{
			return -1f;
		}
		float num2 = (stdInPack + (flag ? spcInPack : 0f)) / num;
		if (float.IsNaN(num2))
		{
			return -1f;
		}
		if (!(num2 < 0f))
		{
			if (!(num2 > 1f))
			{
				return num2;
			}
			return 1f;
		}
		return 0f;
	}
}
