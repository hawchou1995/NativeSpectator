using UnityEngine;

namespace ForgeUI;

internal sealed class LookSprite
{
	private readonly string _name;

	private Sprite? _sprite;

	private HudLook? _look;

	internal LookSprite(string name)
	{
		_name = name;
	}

	internal Sprite? Get(HudLook look)
	{
		if (look == _look && _sprite != null && !_sprite.WasCollected)
		{
			return _sprite;
		}
		_look = look;
		return _sprite = look.Sprite(_name);
	}
}
