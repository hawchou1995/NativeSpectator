using System;
using HawReplayFoundation;
using HawReplayVisual;
using UnityEngine;

namespace ForgeReplay;

internal static class ReplayAssist
{
	private const float BrightRange = 512f;

	private static float _brightLevel = 0.55f;

	private static bool _fog;

	private static bool _bright;

	private static bool _allies = true;

	private static AmbientLease? _lease;

	private static float _fogAsked = float.MinValue;

	private static readonly OutlineHandle?[] Ally = new OutlineHandle[4];

	private static readonly int[] Seen = new int[4] { -1, -1, -1, -1 };

	private static int _viewedSeen = -1;

	internal static bool Fog
	{
		get
		{
			return _fog;
		}
		set
		{
			if (_fog != value)
			{
				_fog = value;
				if (!value)
				{
					RestoreFog();
				}
			}
		}
	}

	internal static bool Bright
	{
		get
		{
			return _bright;
		}
		set
		{
			if (_bright != value)
			{
				_bright = value;
				if (!value)
				{
					RestoreBright();
				}
			}
		}
	}

	internal static bool Allies
	{
		get
		{
			return _allies;
		}
		set
		{
			_allies = value;
			if (!value)
			{
				RemoveAllies();
			}
		}
	}

	internal static void BrightAt(float level)
	{
		_brightLevel = level;
		if (_bright)
		{
			RestoreBright();
		}
		_bright = true;
	}

	internal static string State()
	{
		PreLitVolume current = PreLitVolume.Current;
		string text = ((current == null) ? "fog volume none" : ("fog density " + current.m_fogDensity.ToString("0.#####") + " boost " + current.m_densityHeightMaxBoost.ToString("0.#####")));
		uint num;
		try
		{
			num = WorldStates.CurrentFog();
		}
		catch (Exception)
		{
			num = 0u;
		}
		string[] obj = new string[8]
		{
			"assist fog ",
			_fog ? "on" : "off",
			" brightness ",
			null,
			null,
			null,
			null,
			null
		};
		object obj2;
		if (!_bright)
		{
			obj2 = "off";
		}
		else
		{
			string text2 = _brightLevel.ToString("0.##");
			AmbientLease lease = _lease;
			obj2 = "on " + text2 + ((lease != null && lease.Active) ? " lease" : " no-lease");
		}
		obj[3] = (string)obj2;
		obj[4] = " | ";
		obj[5] = text;
		obj[6] = " level-fog-block ";
		obj[7] = num.ToString();
		return string.Concat(obj);
	}

	internal static void Frame(int viewed, bool eyes)
	{
		if (_fog)
		{
			HoldFog();
		}
		if (_bright)
		{
			HoldBright();
		}
		int num = (eyes ? viewed : (-1));
		bool flag = num != _viewedSeen;
		_viewedSeen = num;
		bool flag2 = flag || Time.frameCount % 60 == 0;
		for (int i = 0; i < 4; i++)
		{
			StandIn standIn = Puppeteer.StandInOf(i);
			int num2 = standIn?.Version ?? (-1);
			if (!flag2 && num2 == Seen[i])
			{
				continue;
			}
			if (!_allies || standIn == null || (eyes && i == viewed))
			{
				Ally[i]?.Remove();
				Ally[i] = null;
				Seen[i] = -1;
				continue;
			}
			if (!flag && num2 == Seen[i])
			{
				OutlineHandle outlineHandle = Ally[i];
				if (outlineHandle != null && outlineHandle.Active)
				{
					continue;
				}
			}
			Seen[i] = num2;
			Ally[i]?.Remove();
			Color color = ReplayScreen.SlotColour(i);
			Ally[i] = Outlines.Add("NAinfini.ForgeReplay", standIn.Body, new OutlineColor(color.r, color.g, color.b, 0.95f), 10, 0f, xRay: true);
		}
	}

	internal static void Reset()
	{
		if (_fog)
		{
			RestoreFog();
		}
		if (_bright)
		{
			RestoreBright();
		}
		_fog = (_bright = false);
		_allies = true;
		RemoveAllies();
		_viewedSeen = -1;
		Array.Fill(Seen, -1);
	}

	private static void RemoveAllies()
	{
		for (int i = 0; i < 4; i++)
		{
			Ally[i]?.Remove();
			Ally[i] = null;
		}
		Array.Fill(Seen, -1);
	}

	private static void HoldFog()
	{
		try
		{
			PreLitVolume current = PreLitVolume.Current;
			if (!(current == null) && (!(current.m_fogDensity <= 0.0001f) || !(current.m_densityHeightMaxBoost <= 0.0001f)) && !(HawReplayFoundation.Frame.UnscaledTime - _fogAsked < 1f))
			{
				_fogAsked = HawReplayFoundation.Frame.UnscaledTime;
				if (!WorldStates.ClearFog())
				{
					Plugin.Logger.ErrorOnce("Clearing the fog failed: the level has no environment manager.");
					_fog = false;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("Clearing the fog failed: " + ex.Message);
			_fog = false;
		}
	}

	private static void RestoreFog()
	{
		_fogAsked = float.MinValue;
		try
		{
			WorldStates.LevelFog();
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The fog could not be put back: " + ex.Message);
		}
	}

	private static void HoldBright()
	{
		try
		{
			AmbientLease lease = _lease;
			if (lease == null || !lease.Active)
			{
				_lease = Ambient.Lease("NAinfini.ForgeReplay", _brightLevel, 512f, ReplayScreen.White);
			}
			if (!_lease.Active)
			{
				Plugin.Logger.ErrorOnce("Global brightness failed: the local player has no ambient light.");
				_bright = false;
			}
			else
			{
				_lease.Follow(ReplayCamera.Shown);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("Global brightness failed: " + ex.Message);
			_bright = false;
		}
	}

	private static void RestoreBright()
	{
		try
		{
			_lease?.Release();
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The ambient light could not be put back: " + ex.Message);
		}
		_lease = null;
	}
}
