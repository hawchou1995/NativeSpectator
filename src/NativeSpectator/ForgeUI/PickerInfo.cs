using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class PickerInfo
{
	public string Title = "";

	public string Subtitle = "";

	public Color? Accent;

	public string Body = "";

	public Sprite? Icon;

	public Color? Swatch;

	public IReadOnlyList<Sprite> Badges = Array.Empty<Sprite>();

	public IReadOnlyList<PickerStat> Stats = Array.Empty<PickerStat>();

	public IReadOnlyList<PickerReadout> Readouts = Array.Empty<PickerReadout>();
}
