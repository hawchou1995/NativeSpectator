namespace ForgeReplay;

internal static class ReplayView
{
	internal static ViewMode Select(ViewMode mode, int current, int chosen)
	{
		if (chosen != current)
		{
			if (mode != 0)
			{
				return mode;
			}
			return ViewMode.Orbit;
		}
		if ((mode != ViewMode.Follow && mode != ViewMode.Orbit) || 1 == 0)
		{
			return ViewMode.Orbit;
		}
		return ViewMode.Eye;
	}

	internal static ViewMode NextPersonView(ViewMode mode)
	{
		return mode switch
		{
			ViewMode.Orbit => ViewMode.Follow,
			ViewMode.Follow => ViewMode.Eye,
			ViewMode.Eye => ViewMode.Free,
			_ => ViewMode.Orbit,
		};
	}

	internal static int Next(bool[] present, int current, int direction)
	{
		int num = present.Length;
		for (int i = 1; i <= num; i++)
		{
			int num2 = ((current + direction * i) % num + num) % num;
			if (present[num2])
			{
				return num2;
			}
		}
		return current;
	}

	internal static float EyeHeight(int locomotion)
	{
		return locomotion switch
		{
			1 => 0.95f,
			7 => 0.45f,
			_ => 1.6f,
		};
	}
}
