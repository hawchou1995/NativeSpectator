using System;

namespace ForgeAudio;

internal static class AudioCategories
{
	internal const int Count = 9;

	internal static readonly string[] Names = new string[9] { "ui", "weapon", "explosion", "debris", "ambience", "voice", "vehicle", "device", "music" };

	internal static readonly int[] Limits = new int[9] { 8, 16, 10, 12, 8, 4, 48, 10, 2 };

	internal static readonly string[] Meanings = new string[9] { "menus, prompts, confirmations and warnings", "gunfire, reloads and weapon handling", "blasts and impacts", "falling debris, shrapnel and settling rubble", "beds, hums and room tones", "speech and radio voices", "suits, drop pods and other vehicles: steps, servos, engines", "machines in the world: beacons, turrets, supply pods, terminals", "music" };

	internal static string Known => string.Join(", ", Names);

	internal static string Name(AudioCategory category)
	{
		return Names[(int)category];
	}

	internal static int Bit(AudioCategory category)
	{
		return 1 << (int)category;
	}

	internal static bool TryParse(string? name, out AudioCategory category)
	{
		int num = ((name == null) ? (-1) : Array.IndexOf<string>(Names, name));
		category = ((num >= 0) ? ((AudioCategory)num) : AudioCategory.Ui);
		return num >= 0;
	}
}
