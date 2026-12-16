using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class PickerScheme
{
	public string Name = "";

	public IReadOnlyList<Color> Colours = Array.Empty<Color>();

	public bool Chosen;
}
