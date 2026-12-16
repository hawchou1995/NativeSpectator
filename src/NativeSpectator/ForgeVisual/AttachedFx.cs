using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class AttachedFx
{
	private readonly EX_SpriteMuzzleFlash _flash;

	private readonly int _seen;

	public bool Alive
	{
		get
		{
			if (_flash != null)
			{
				return !_flash.WasCollected;
			}
			return false;
		}
	}

	public Transform? Transform
	{
		get
		{
			if (!Alive)
			{
				return null;
			}
			return _flash.transform;
		}
	}

	internal AttachedFx(EX_SpriteMuzzleFlash flash, int seen)
	{
		_flash = flash;
		_seen = seen;
	}

	public void Play()
	{
		if (Alive)
		{
			if (Recording.Watched)
			{
				Transform transform = _flash.transform;
				ShownEffect effect = new ShownEffect(ShownKind.Play, _seen, 0, transform.position, transform.forward, float.NaN, Color.white);
				Recording.Effect(in effect);
			}
			_flash.Play();
		}
	}

	public void Destroy()
	{
		if (Alive)
		{
			Object.Destroy(_flash.gameObject);
		}
	}
}
