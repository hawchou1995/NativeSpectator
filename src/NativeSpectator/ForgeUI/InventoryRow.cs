using System;
using Player;
using UnityEngine;

namespace ForgeUI;

public readonly struct InventoryRow
{
	public InventorySlot Slot { get; }

	public string Key { get; }

	public string Kind { get; }

	public string Name { get; }

	public bool Selected { get; }

	public int Clip { get; }

	public int Reserve { get; }

	public float ReserveRel { get; }

	public bool Infinite { get; }

	public float Stamina { get; }

	public Sprite? Icon { get; }

	public int ClipSize { get; }

	public int ReserveMax { get; }

	public float TotalRel
	{
		get
		{
			if (Clip < 0 || Reserve < 0 || ClipSize <= 0 || ReserveMax < 0)
			{
				return -1f;
			}
			return Math.Clamp((float)(Clip + Reserve) / (float)(ClipSize + ReserveMax), 0f, 1f);
		}
	}

	internal InventoryRow(InventorySlot slot, string key, string kind, string name, bool selected, int clip, int reserve, float reserveRel, bool infinite, float stamina, Sprite? icon, int clipSize, int reserveMax)
	{
		ReserveMax = reserveMax;
		Slot = slot;
		Key = key;
		Kind = kind;
		Name = name;
		Selected = selected;
		Clip = clip;
		Reserve = reserve;
		ReserveRel = reserveRel;
		Infinite = infinite;
		Stamina = stamina;
		Icon = icon;
		ClipSize = clipSize;
	}

	internal InventoryRow WithStamina(float stamina)
	{
		return new InventoryRow(Slot, Key, Kind, Name, Selected, Clip, Reserve, ReserveRel, Infinite, stamina, Icon, ClipSize, ReserveMax);
	}

	internal InventoryRow WithAmmo(in LoadoutAmmo ammo)
	{
		return new InventoryRow(Slot, Key, Kind, Name, Selected, ammo.Clip, ammo.Reserve, (ammo.ReserveMax > 0) ? Math.Clamp((float)ammo.Reserve / (float)ammo.ReserveMax, 0f, 1f) : ReserveRel, Infinite, Stamina, Icon, (ammo.ClipSize > 0) ? ammo.ClipSize : ClipSize, (ammo.ReserveMax > 0) ? ammo.ReserveMax : ReserveMax);
	}
}
