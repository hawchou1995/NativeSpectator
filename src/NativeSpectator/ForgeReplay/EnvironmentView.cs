using System;
using HawReplayFoundation;

namespace ForgeReplay;

internal static class EnvironmentView
{
	private static uint _recorded;

	private static uint _shown;

	private static bool _cleared;

	private static bool _changed;

	internal static void Begin()
	{
		_recorded = 0u;
		_changed = false;
		_cleared = ReplayAssist.Fog;
		try
		{
			_shown = WorldStates.CurrentFog();
		}
		catch (Exception ex)
		{
			_shown = 0u;
			Plugin.Logger.ErrorOnce("The level's fog could not be read: " + ex.Message);
		}
	}

	internal static void Recorded(uint fogId)
	{
		_recorded = fogId;
		Apply();
	}

	internal static void Frame()
	{
		bool fog = ReplayAssist.Fog;
		if (fog == _cleared)
		{
			return;
		}
		_cleared = fog;
		if (!fog)
		{
			_changed = false;
			try
			{
				_shown = WorldStates.CurrentFog();
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("The level's fog could not be read: " + ex.Message);
			}
			Apply();
		}
	}

	private static void Apply()
	{
		if (ReplayAssist.Fog)
		{
			return;
		}
		try
		{
			if (_recorded == 0)
			{
				if (_changed)
				{
					WorldStates.LevelFog();
					_shown = WorldStates.CurrentFog();
					_changed = false;
				}
			}
			else if (_recorded != _shown)
			{
				if (!WorldStates.Fog(_recorded))
				{
					Plugin.Logger.ErrorOnce("The recorded fog " + _recorded + " could not be shown: the level has no environment manager.");
					return;
				}
				_shown = _recorded;
				_changed = true;
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The fog " + _recorded + " (0: the level's own) could not be shown: " + ex.Message);
		}
	}

	internal static void Reset()
	{
		if (_changed && !ReplayAssist.Fog)
		{
			try
			{
				WorldStates.LevelFog();
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("The level's fog could not be put back: " + ex.Message);
			}
		}
		_recorded = (_shown = 0u);
		_changed = false;
	}
}
