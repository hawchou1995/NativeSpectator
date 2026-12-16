using System;
using UnityEngine;

namespace ForgeVisual;

public sealed class AmbientLease
{
	private FieldLeases<float>.Entry? _intensity;

	private FieldLeases<float>.Entry? _range;

	private FieldLeases<Color>.Entry? _color;

	private FieldLeases<Color>.Entry? _playerColor;

	private bool _released;

	private bool _placed;

	private Vector3 _place;

	private IntPtr _placedLight;

	public string Owner { get; }

	public bool Active
	{
		get
		{
			if (!_released)
			{
				FieldLeases<float>.Entry intensity = _intensity;
				if (intensity == null || !intensity.Alive)
				{
					intensity = _range;
					if (intensity == null || !intensity.Alive)
					{
						return _color?.Alive ?? false;
					}
				}
				return true;
			}
			return false;
		}
	}

	public int OwnedFields
	{
		get
		{
			if (!_released)
			{
				return Owns(Ambient.Intensity, _intensity, 1) | Owns(Ambient.Range, _range, 2) | Owns(Ambient.LightColor, _color, 4) | Owns(Ambient.PlayerColor, _playerColor, 8);
			}
			return 0;
		}
	}

	internal AmbientLease(string owner)
	{
		Owner = owner;
	}

	private static int Owns<T>(FieldLeases<T> field, FieldLeases<T>.Entry? entry, int bit) where T : struct
	{
		if (entry == null || !field.Owns(entry))
		{
			return 0;
		}
		return bit;
	}

	public void Set(float? brightness, float? range, Color? color, float seconds = 0f)
	{
		if (!_released)
		{
			Hold(Ambient.Intensity, ref _intensity, brightness, seconds);
			Hold(Ambient.Range, ref _range, range, seconds);
			Hold(Ambient.LightColor, ref _color, color, seconds);
			Hold(Ambient.PlayerColor, ref _playerColor, color, seconds);
		}
	}

	private static void Hold<T>(FieldLeases<T> field, ref FieldLeases<T>.Entry? entry, T? value, float seconds) where T : struct
	{
		if (value.HasValue)
		{
			T valueOrDefault = value.GetValueOrDefault();
			entry = (Ambient.Bind() ? field.Hold(entry, valueOrDefault, seconds) : null);
		}
		else if (entry != null)
		{
			field.Drop(entry, seconds);
			entry = null;
		}
	}

	public void Follow(Vector3 world)
	{
		if (!Active)
		{
			return;
		}
		EffectLight light = Ambient.Light;
		if ((object)light != null)
		{
			if (!_placed || _placedLight != light.Pointer)
			{
				_place = light.transform.localPosition;
				_placed = true;
				_placedLight = light.Pointer;
			}
			light.transform.position = world;
		}
	}

	public void Release(float seconds = 0f)
	{
		if (_released)
		{
			return;
		}
		Set(null, null, null, seconds);
		_released = true;
		if (_placed)
		{
			EffectLight light = Ambient.Light;
			if ((object)light != null && light.Pointer == _placedLight)
			{
				light.transform.localPosition = _place;
			}
		}
		_placed = false;
	}
}
