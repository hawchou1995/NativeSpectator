using System.Globalization;

namespace ForgeUI;

public readonly struct HudBox
{
	public float Left { get; }

	public float Bottom { get; }

	public float Right { get; }

	public float Top { get; }

	public float Width => Right - Left;

	public float Height => Top - Bottom;

	public HudBox(float left, float bottom, float right, float top)
	{
		Left = left;
		Bottom = bottom;
		Right = right;
		Top = top;
	}

	public bool Overlaps(HudBox other)
	{
		if (Left < other.Right && other.Left < Right && Bottom < other.Top)
		{
			return other.Bottom < Top;
		}
		return false;
	}

	public override string ToString()
	{
		return "(" + N(Left) + ", " + N(Bottom) + ")-(" + N(Right) + ", " + N(Top) + ")";
	}

	internal static string N(float n)
	{
		return n.ToString("0.#", CultureInfo.InvariantCulture);
	}
}
