using System;
using System.Collections.Generic;

namespace ForgeUI;

public sealed class UIChoice : UIPick
{
	public IReadOnlyList<string> Options { get; }

	public UIChoice(string label, IReadOnlyList<string> options, Func<int> get, Action<int> set)
		: base(label, options?.Count ?? 0, get, set)
	{
		Options = options;
	}
}
