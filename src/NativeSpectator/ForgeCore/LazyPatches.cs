using System;
using HarmonyLib;

namespace ForgeCore;

public sealed class LazyPatches
{
	private readonly string _modId;

	private readonly Action<Harmony> _install;

	private bool _tried;

	internal LazyPatches(string modId, Action<Harmony> install)
	{
		_modId = modId;
		_install = install;
	}

	public void Ensure()
	{
		if (_tried)
		{
			return;
		}
		_tried = true;
		try
		{
			_install(new Harmony(_modId + ".lazy"));
		}
		catch (Exception ex)
		{
			Log.For(_modId).ErrorOnce("core-hooks-could-not-be-put-feature", "Hooks of " + _modId + " could not be put on; the feature they serve stays unpatched: " + ex);
		}
	}
}
