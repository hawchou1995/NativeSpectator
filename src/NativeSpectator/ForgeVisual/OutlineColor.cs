using System;

namespace ForgeVisual;

public readonly struct OutlineColor : IEquatable<OutlineColor>
{
	public float R { get; }

	public float G { get; }

	public float B { get; }

	public float A { get; }

	internal bool Valid
	{
		get
		{
			if (float.IsFinite(R) && float.IsFinite(G) && float.IsFinite(B) && R >= 0f && G >= 0f && B >= 0f)
			{
				float a = A;
				if (a >= 0f)
				{
					return a <= 1f;
				}
				return false;
			}
			return false;
		}
	}

	public OutlineColor(float r, float g, float b, float a = 1f)
	{
		R = r;
		G = g;
		B = b;
		A = a;
	}

	public bool Equals(OutlineColor other)
	{
		if (R == other.R && G == other.G && B == other.B)
		{
			return A == other.A;
		}
		return false;
	}

	public override bool Equals(object? obj)
	{
		if (obj is OutlineColor other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(R, G, B, A);
	}
}
