using System;

namespace ForgeUI;

internal readonly record struct ScreenKey(int Width, int Height, float FieldOfView, float Scale)
{
	public bool Same(in ScreenKey other)
	{
		if (Width == other.Width && Height == other.Height && Math.Abs(FieldOfView - other.FieldOfView) < 0.05f)
		{
			return Math.Abs(Scale - other.Scale) <= 0.001f * Math.Max(1f, Math.Abs(Scale));
		}
		return false;
	}
}
