using System;

namespace ForgeUI;

internal static class InteractionReading
{
	internal static InteractionStyle Style(int game)
	{
		return game switch
		{
			0 => InteractionStyle.Usable,
			1 => InteractionStyle.Message,
			2 => InteractionStyle.Scan,
			3 => InteractionStyle.Warning,
			4 => InteractionStyle.ScanAlarm,
			_ => InteractionStyle.Message,
		};
	}

	internal static ScanRequirement Requirement(int game)
	{
		return game switch
		{
			1 => ScanRequirement.All,
			2 => ScanRequirement.Solo,
			_ => ScanRequirement.Any,
		};
	}

	internal static float Fill(bool shown, float width, float full)
	{
		if (!shown || !(full > 0f) || !(width > 0f))
		{
			return -1f;
		}
		return Math.Clamp(width / full, 0f, 1f);
	}
}
