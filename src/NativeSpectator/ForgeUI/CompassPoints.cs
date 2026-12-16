using System;

namespace ForgeUI;

internal static class CompassPoints
{
	public const int Kinds = 17;

	private static readonly float[][] Glyphs = new float[17][]
	{
		new float[16]
		{
			0f, 1f, 1f, 0f, 1f, 0f, 0f, -1f, 0f, -1f,
			-1f, 0f, -1f, 0f, 0f, 1f
		},
		new float[8] { -1f, -1f, 1f, 1f, -1f, 1f, 1f, -1f },
		new float[12]
		{
			-0.6f, -1f, -0.6f, 0.7f, 0f, -1f, 0f, 1f, 0.6f, -1f,
			0.6f, 0.7f
		},
		new float[8] { 0f, -1f, 0f, 1f, -1f, 0f, 1f, 0f },
		new float[8] { -1f, 1f, 1f, 1f, 0f, 1f, 0f, -1f },
		new float[24]
		{
			0f, 1f, 0.87f, 0.5f, 0.87f, 0.5f, 0.87f, -0.5f, 0.87f, -0.5f,
			0f, -1f, 0f, -1f, -0.87f, -0.5f, -0.87f, -0.5f, -0.87f, 0.5f,
			-0.87f, 0.5f, 0f, 1f
		},
		new float[16]
		{
			-0.8f, -0.8f, 0.8f, -0.8f, 0.8f, -0.8f, 0.8f, 0.8f, 0.8f, 0.8f,
			-0.8f, 0.8f, -0.8f, 0.8f, -0.8f, -0.8f
		},
		new float[20]
		{
			-0.8f, -0.8f, 0.8f, -0.8f, 0.8f, -0.8f, 0.8f, 0.8f, 0.8f, 0.8f,
			-0.8f, 0.8f, -0.8f, 0.8f, -0.8f, -0.8f, -0.8f, 0.2f, 0.8f, 0.2f
		},
		new float[24]
		{
			-1f, 1f, 1f, 1f, 1f, 1f, 1f, -0.3f, 1f, -0.3f,
			-1f, -0.3f, -1f, -0.3f, -1f, 1f, 0f, -0.3f, 0f, -1f,
			-0.5f, -1f, 0.5f, -1f
		},
		new float[16]
		{
			-0.8f, -1f, -0.8f, 1f, -0.8f, 1f, 0.8f, 1f, 0.8f, 1f,
			0.8f, -1f, 0f, 1f, 0f, -1f
		},
		new float[12]
		{
			0.3f, 1f, -0.4f, 0f, -0.4f, 0f, 0.4f, 0f, 0.4f, 0f,
			-0.3f, -1f
		},
		new float[16]
		{
			0f, 1f, 1f, -0.8f, 1f, -0.8f, -1f, -0.8f, -1f, -0.8f,
			0f, 1f, 0f, 0.4f, 0f, -0.3f
		},
		new float[12]
		{
			-0.7f, -1f, -0.7f, 1f, -0.7f, 1f, 0.8f, 0.6f, 0.8f, 0.6f,
			-0.7f, 0.2f
		},
		new float[20]
		{
			-0.5f, -1f, 0.5f, -1f, 0.5f, -1f, 0.5f, 1f, 0.5f, 1f,
			-0.5f, 1f, -0.5f, 1f, -0.5f, -1f, -0.5f, 0.4f, 0.5f, 0.4f
		},
		new float[32]
		{
			0f, 1f, 0f, 0.55f, 0f, -1f, 0f, -0.55f, 1f, 0f,
			0.55f, 0f, -1f, 0f, -0.55f, 0f, 0f, 0.3f, 0.3f, 0f,
			0.3f, 0f, 0f, -0.3f, 0f, -0.3f, -0.3f, 0f, -0.3f, 0f,
			0f, 0.3f
		},
		new float[32]
		{
			0f, 1f, 1f, 0f, 1f, 0f, 0f, -1f, 0f, -1f,
			-1f, 0f, -1f, 0f, 0f, 1f, 0f, 0.4f, 0.4f, 0f,
			0.4f, 0f, 0f, -0.4f, 0f, -0.4f, -0.4f, 0f, -0.4f, 0f,
			0f, 0.4f
		},
		new float[16]
		{
			-0.8f, -0.7f, 0f, 0.9f, 0f, 0.9f, 0.8f, -0.7f, 0.8f, -0.7f,
			0f, -0.2f, 0f, -0.2f, -0.8f, -0.7f
		}
	};

	public static bool Shown(CompassPointKind kind, bool teammates)
	{
		if (!teammates)
		{
			return kind != CompassPointKind.Teammate;
		}
		return true;
	}

	public static ReadOnlySpan<float> Glyph(CompassPointKind kind)
	{
		return ((uint)kind < (uint)Glyphs.Length) ? Glyphs[(uint)kind] : Glyphs[0];
	}
}
