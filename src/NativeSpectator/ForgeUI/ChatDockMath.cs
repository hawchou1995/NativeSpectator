using System;

namespace ForgeUI;

internal static class ChatDockMath
{
	public const float Pad = 10f;

	public const float InputRow = 25f;

	public const float Line = 20f;

	public const int DefaultLines = 6;

	public const int MaxLines = 20;

	public const float FadeInSeconds = 0.12f;

	public const float FadeOutSeconds = 0.2f;

	public const float IdleFadeSeconds = 1.5f;

	public static int Lines(int lines)
	{
		return Math.Clamp(lines, 1, 20);
	}

	public static float SlotHeight(int lines, float line, float inputRow)
	{
		return 20f + Math.Max(0f, inputRow) + (float)Lines(lines) * Math.Max(0f, line);
	}

	public static float Ceiling(HudBox slot)
	{
		return slot.Top - 10f;
	}

	public static float IdleCeiling(HudBox slot, float inputRow, float line, int idleLines)
	{
		return Math.Min(Ceiling(slot), Corner(slot).Y + Math.Max(0f, inputRow) + (float)Lines(idleLines) * Math.Max(0f, line));
	}

	public static bool Overflows(float ceiling, float lineTop)
	{
		return lineTop > ceiling + 0.5f;
	}

	public static float IdleAlpha(float since, float idleSeconds, float opacity)
	{
		float num = Math.Clamp(opacity, 0f, 1f);
		float num2 = Math.Max(0f, since) - Math.Max(0f, idleSeconds);
		if (!(num2 <= 0f))
		{
			return num * Math.Clamp(1f - num2 / 1.5f, 0f, 1f);
		}
		return num;
	}

	public static (float X, float Y) Corner(HudBox slot)
	{
		return (X: slot.Left + 10f, Y: slot.Bottom + 10f);
	}

	public static HudBox Plate(HudBox slot, float contentTop, float inputRow)
	{
		float item = Corner(slot).Y;
		float num = Math.Max(Math.Max(0f, inputRow), contentTop - item);
		float num2 = Math.Min(slot.Height, num + 20f);
		return new HudBox(slot.Left, slot.Bottom, slot.Right, slot.Bottom + num2);
	}

	public static float TextSize(float hudSize, float px, float scale, float line)
	{
		float num = hudSize * px / 20f * scale;
		if (!(num > 0f))
		{
			return 0f;
		}
		return Math.Min(num, 0.95f * line);
	}

	public static float Fade(float alpha, bool typing, float dt)
	{
		float num = Math.Max(0f, dt) / (typing ? 0.12f : 0.2f);
		return Math.Clamp(typing ? (alpha + num) : (alpha - num), 0f, 1f);
	}
}
