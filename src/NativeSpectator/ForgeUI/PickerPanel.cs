using System;
using System.Collections.Generic;

namespace ForgeUI;

public sealed class PickerPanel
{
	public string SchemesTitle = "";

	public IReadOnlyList<PickerScheme> Schemes = Array.Empty<PickerScheme>();

	public IReadOnlyList<UIControl> SchemeControls = Array.Empty<UIControl>();

	public string ControlsTitle = "";

	public IReadOnlyList<UIControl> Controls = Array.Empty<UIControl>();

	public float RowScale = 1f;

	internal int SchemeControlCount
	{
		get
		{
			if (Schemes.Count <= 0)
			{
				return 0;
			}
			return SchemeControls.Count;
		}
	}

	internal int ControlCount => SchemeControlCount + Controls.Count;

	internal UIControl Control(int i)
	{
		if (i >= SchemeControlCount)
		{
			return Controls[i - SchemeControlCount];
		}
		return SchemeControls[i];
	}
}
