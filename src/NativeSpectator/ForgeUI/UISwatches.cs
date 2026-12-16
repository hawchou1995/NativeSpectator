using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class UISwatches : UIPick
{
	public IReadOnlyList<Color> Colours { get; }

	public UISwatches(string label, IReadOnlyList<Color> colours, Func<int> get, Action<int> set)
		: base(label, colours?.Count ?? 0, get, set)
	{
		Colours = colours;
	}
}
