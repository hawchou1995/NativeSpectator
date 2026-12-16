using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class PowerOnSpec
{
	public IReadOnlyList<float[]> Panels { get; init; } = Array.Empty<float[]>();

	public IReadOnlyList<float[]> Seams { get; init; } = Array.Empty<float[]>();

	public PowerOnTimeline Timeline { get; init; }

	public Color Tint { get; init; } = new Color(0.8f, 0.94f, 1f, 1f);

	public Color ChannelLeft { get; init; } = new Color(1f, 0f, 0f, 1f);

	public Color ChannelMiddle { get; init; } = new Color(0f, 1f, 0f, 1f);

	public Color ChannelRight { get; init; } = new Color(0f, 0f, 1f, 1f);

	public int Priority { get; init; } = 50;

	public Shader? Shader { get; init; }
}
