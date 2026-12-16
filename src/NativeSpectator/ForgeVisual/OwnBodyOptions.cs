using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public sealed class OwnBodyOptions
{
	public bool HeadAndArms { get; set; } = true;

	public Camera? Camera { get; set; }

	public IReadOnlyList<string>? Skip { get; set; }

	public bool KeepHead { get; set; }
}
