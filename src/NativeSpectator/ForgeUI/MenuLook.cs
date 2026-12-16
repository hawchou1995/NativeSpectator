using System;
using System.Globalization;
using UnityEngine;

namespace ForgeUI;

internal static class MenuLook
{
	internal static readonly Color Ink = new Color(0.047f, 0.063f, 0.075f, 1f);

	internal static readonly Color Panel = new Color(0.067f, 0.086f, 0.102f, 1f);

	internal static readonly Color Raised = new Color(0.118f, 0.145f, 0.165f, 1f);

	internal static readonly Color Bay = new Color(0.09f, 0.11f, 0.125f, 1f);

	internal static readonly Color Line = new Color(0.92f, 0.94f, 0.96f, 1f);

	internal static readonly Color LineMid = new Color(0.92f, 0.94f, 0.96f, 0.5f);

	internal static readonly Color LineDim = new Color(0.92f, 0.94f, 0.96f, 0.22f);

	internal static readonly Color LineFaint = new Color(0.92f, 0.94f, 0.96f, 0.12f);

	internal static readonly Color Text = new Color(0.84f, 0.87f, 0.89f, 1f);

	internal static readonly Color Body = new Color(0.73f, 0.76f, 0.78f, 1f);

	internal static readonly Color Dim = new Color(0.561f, 0.608f, 0.631f, 1f);

	internal static readonly Color Amber = new Color(0.949f, 0.639f, 0.227f, 1f);

	private static readonly string[] Numbers = BuildNumbers();

	internal static string Number(int n)
	{
		if (n < 1 || n > Numbers.Length)
		{
			return n.ToString(CultureInfo.InvariantCulture);
		}
		return Numbers[n - 1];
	}

	private static string[] BuildNumbers()
	{
		string[] array = new string[12];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (i + 1).ToString("00", CultureInfo.InvariantCulture);
		}
		return array;
	}

	internal static string Hex(Color c)
	{
		return ((Channel(c.r) << 16) | (Channel(c.g) << 8) | Channel(c.b)).ToString("X6", CultureInfo.InvariantCulture);
		static int Channel(float v)
		{
			return (int)Math.Round(Math.Clamp(v, 0f, 1f) * 255f);
		}
	}

	internal static Color Faded(Color c, float alpha)
	{
		return new Color(c.r, c.g, c.b, c.a * alpha);
	}
}
