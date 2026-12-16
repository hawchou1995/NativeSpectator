using ForgeCore;
using Player;
using UnityEngine;

namespace ForgeVisual;

public static class Ambient
{
	private static LocalPlayerAgent? _player;

	private static EffectLight? _light;

	internal static readonly FieldLeases<float> Intensity = new FieldLeases<float>(() => _light.Intensity, delegate(float v)
	{
		_light.Intensity = v;
	}, Mathf.Lerp);

	internal static readonly FieldLeases<float> Range = new FieldLeases<float>(() => _light.Range, delegate(float v)
	{
		_light.Range = v;
	}, Mathf.Lerp);

	internal static readonly FieldLeases<Color> LightColor = new FieldLeases<Color>(() => _light.Color, delegate(Color v)
	{
		_light.Color = v;
	}, Color.Lerp, SameColor);

	internal static readonly FieldLeases<Color> PlayerColor = new FieldLeases<Color>(() => _player.m_ambientLightColor, delegate(Color v)
	{
		_player.m_ambientLightColor = v;
	}, Color.Lerp, SameColor);

	public static AmbientValues? Native
	{
		get
		{
			if (!Bind())
			{
				return null;
			}
			return new AmbientValues(Intensity.Native, Range.Native, LightColor.Native);
		}
	}

	public static bool Fading
	{
		get
		{
			if (!Intensity.Moving && !Range.Moving && !LightColor.Moving)
			{
				return PlayerColor.Moving;
			}
			return true;
		}
	}

	internal static EffectLight? Light
	{
		get
		{
			if (!Bind())
			{
				return null;
			}
			return _light;
		}
	}

	private static bool SameColor(Color a, Color b)
	{
		if (a.r.Equals(b.r) && a.g.Equals(b.g) && a.b.Equals(b.b))
		{
			return a.a.Equals(b.a);
		}
		return false;
	}

	public static AmbientLease Lease(string owner, float? brightness = null, float? range = null, Color? color = null, float seconds = 0f)
	{
		AmbientLease ambientLease = new AmbientLease(owner);
		ambientLease.Set(brightness, range, color, seconds);
		return ambientLease;
	}

	internal static bool Bind()
	{
		LocalPlayerAgent localPlayerAgent = Players.Local?.TryCast<LocalPlayerAgent>();
		EffectLight effectLight = localPlayerAgent?.m_ambientLight;
		if (localPlayerAgent == null || effectLight == null || localPlayerAgent.WasCollected || effectLight.WasCollected)
		{
			Forget();
			return false;
		}
		if (_light != null && _light.Pointer == effectLight.Pointer && _player.Pointer == localPlayerAgent.Pointer)
		{
			return true;
		}
		Forget();
		_player = localPlayerAgent;
		_light = effectLight;
		return true;
	}

	private static void Forget()
	{
		if (!(_light == null) || !(_player == null))
		{
			Intensity.Abandon();
			Range.Abandon();
			LightColor.Abandon();
			PlayerColor.Abandon();
			_light = null;
			_player = null;
		}
	}

	internal static void Tick(float deltaSeconds)
	{
		if ((Intensity.Live || Range.Live || LightColor.Live || PlayerColor.Live) && Bind())
		{
			Intensity.Tick(deltaSeconds);
			Range.Tick(deltaSeconds);
			LightColor.Tick(deltaSeconds);
			PlayerColor.Tick(deltaSeconds);
		}
	}
}
