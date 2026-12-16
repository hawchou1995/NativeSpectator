using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

internal sealed class ScreenPanelsSpec
{
	public IReadOnlyList<float[]> Panels { get; init; } = Array.Empty<float[]>();

	public IReadOnlyList<float[]> Seams { get; init; } = Array.Empty<float[]>();

	public Shader? Shader { get; init; }

	public string StateProperty { get; init; } = "_State";

	public IReadOnlyList<(string Property, Color Colour)> Colours { get; init; } = Array.Empty<(string, Color)>();

	public float SeamPixels { get; init; } = 2.2f;

	public float OutlinePixels { get; init; } = 5f;

	public Color SeamColour { get; init; } = new Color(0.02f, 0.02f, 0.025f, 1f);

	public float OutlineAlpha { get; init; } = 0.45f;

}
