using System;

namespace ForgeAudio;

internal static class CategoryVolume
{
	internal static float Map(AudioCategory category, float master, float sfx, float music, float dialogue, bool muteBackground, bool focused, float kitMaster = 1f, float kitCategory = 1f)
	{
		if (muteBackground && !focused)
		{
			return 0f;
		}
		return Unit(master) * Unit(category switch
		{
			AudioCategory.Music => music,
			AudioCategory.Voice => dialogue,
			_ => sfx,
		}) * Unit(kitMaster) * Unit(kitCategory);
	}

	private static float Unit(float n)
	{
		if (!float.IsFinite(n))
		{
			return 0f;
		}
		return Math.Clamp(n, 0f, 1f);
	}
}
