using System;

namespace ForgeVisual;

internal static class ImportedColour
{
	internal static byte LinearToSrgbByte(float linear)
	{
		return UnitToByte(ColourSpace.ToSrgb(Math.Clamp(linear, 0f, 1f)));
	}

	internal static byte UnitToByte(float value)
	{
		return (byte)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f, MidpointRounding.AwayFromZero);
	}
}
