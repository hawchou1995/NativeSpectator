using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class WheelPage
{
	internal Sprite[]? Shapes;

	internal int ShapesKey;

	public UIText Title { get; set; }

	public IReadOnlyList<WheelItem> Items { get; }

	public WheelPage(UIText title, params WheelItem[] items)
	{
		Title = title ?? UIText.Empty;
		if (items == null || items.Length > 8)
		{
			throw new ArgumentException("A wheel page has 0 to " + 8 + " items.", "items");
		}
		Items = items;
	}
}
