using System;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class ScreenTextWrite
{
	internal static void Set(TextMeshPro? text, string body, Color? color)
	{
		if (text == null)
		{
			return;
		}
		text.SetText(body);
		if (color.HasValue)
		{
			Color valueOrDefault = color.GetValueOrDefault();
			text.color = valueOrDefault;
		}
		if (string.Equals(text.text, body, StringComparison.Ordinal))
		{
			if (!color.HasValue)
			{
				return;
			}
			Color valueOrDefault2 = color.GetValueOrDefault();
			if (text.color.Equals(valueOrDefault2))
			{
				return;
			}
		}
		throw new InvalidOperationException("HUD text did not retain the requested value.");
	}
}
