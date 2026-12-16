using System;
using UnityEngine;

namespace ForgeUI;

public sealed class WheelItem
{
	public string Id { get; }

	public UIText Name { get; set; }

	public Sprite? Icon { get; set; }

	public bool Usable { get; set; } = true;

	public bool Highlight { get; set; }

	public WheelItem(string id, UIText name, Sprite? icon = null)
	{
		Id = id ?? throw new ArgumentNullException("id");
		Name = name ?? UIText.Empty;
		Icon = icon;
	}
}
