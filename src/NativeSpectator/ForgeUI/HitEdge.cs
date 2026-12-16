using System;
using ForgeCore;

namespace ForgeUI;

public sealed class HitEdge
{
	private readonly EdgeFlashes _flashes = new EdgeFlashes();

	private float? _seconds;

	public string Id { get; }

	internal EdgeFlashes Flashes => _flashes;

	public float Seconds
	{
		get
		{
			return _seconds ?? Plugin.HitFlashSeconds;
		}
		set
		{
			_seconds = Math.Max(0.1f, value);
		}
	}

	internal HitEdge(string id)
	{
		Id = id;
	}

	public bool Warm()
	{
		return ScreenStack.Warm();
	}

	public void Flash(float azimuth, float strength)
	{
		_flashes.Seconds = Seconds;
		_flashes.Hit(azimuth, strength, Frame.GameTime);
	}

	public void Clear()
	{
		_flashes.Clear();
	}
}
