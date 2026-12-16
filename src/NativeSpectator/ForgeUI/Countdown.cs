using System;
using System.Globalization;

namespace ForgeUI;

internal static class Countdown
{
	internal const float UrgentSeconds = 3f;

	internal const string UrgentHex = "FF5A3C";

	internal const string NameHex = "D5DEE4";

	internal const float NearReach = 2.4f;

	internal static decimal Tenth(float remaining)
	{
		return decimal.Round((decimal)Math.Max(0f, remaining), 1, MidpointRounding.AwayFromZero);
	}

	internal static bool Urgent(float remaining)
	{
		return remaining <= 3f;
	}

	internal static string NamePart(string name)
	{
		return "<color=#D5DEE4><size=78%><cspace=0.06em><noparse>" + name.ToUpperInvariant() + "</noparse></cspace></size></color>";
	}

	internal static string Digits(float remaining)
	{
		string text = Math.Max(0f, remaining).ToString("0.0", CultureInfo.InvariantCulture);
		int num = text.IndexOf('.');
		return "<size=" + (Urgent(remaining) ? "150" : "128") + "%><b><mspace=0.58em>" + text.Substring(0, num) + "</mspace>.<mspace=0.58em>" + text.Substring(num + 1) + "</mspace></b></size>";
	}

	internal static string Label(string namePart, float remaining, string accentHex, string seconds)
	{
		return namePart + "<space=0.8em><color=#" + (Urgent(remaining) ? "FF5A3C" : accentHex) + "><size=74%>" + seconds + "</size></color>";
	}

	internal static (float X, float Y, float Z) Beside(float eyeX, float eyeY, float eyeZ, float forwardX, float forwardZ, float x, float y, float z, float gap)
	{
		float num = x - eyeX;
		float num2 = z - eyeZ;
		float num3 = MathF.Sqrt(num * num + num2 * num2);
		float num4;
		float num5;
		if (num3 > 0.05f)
		{
			num4 = num / num3;
			num5 = num2 / num3;
		}
		else
		{
			float num6 = MathF.Sqrt(forwardX * forwardX + forwardZ * forwardZ);
			if (num6 * num6 > 0.0001f)
			{
				num4 = forwardX / num6;
				num5 = forwardZ / num6;
			}
			else
			{
				num4 = 0f;
				num5 = 1f;
			}
		}
		float num7 = MathF.Max(num3, 2.4f);
		float num8 = num5;
		float num9 = 0f - num4;
		float num10 = Math.Clamp(eyeY - y - 0.15f, 1f, 2.4f) + num7 * 0.02f;
		float num11 = MathF.Max(0.5f, num7 * gap);
		return (X: eyeX + num4 * num7 + num8 * num11, Y: y + num10, Z: eyeZ + num5 * num7 + num9 * num11);
	}
}
