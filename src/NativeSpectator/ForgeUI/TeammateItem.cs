using UnityEngine;

namespace ForgeUI;

public readonly struct TeammateItem
{
	public bool Present
	{
		get
		{
			if (!(Icon != null) && !(Ammo >= 0f))
			{
				return Infinite;
			}
			return true;
		}
	}

	public Sprite? Icon { get; }

	public float Ammo { get; }

	public bool Infinite { get; }

	internal TeammateItem(Sprite? icon, float ammo, bool infinite)
	{
		Icon = icon;
		Ammo = ammo;
		Infinite = infinite;
	}
}
