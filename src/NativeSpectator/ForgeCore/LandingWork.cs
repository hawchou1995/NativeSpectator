using System;
using System.Collections.Generic;

namespace ForgeCore;

internal static class LandingWork
{
	private static readonly Queue<(string Owner, string Name, Action Run)> Steps = new Queue<(string, string, Action)>();

	internal static void Add(string owner, string name, Action step)
	{
		Steps.Enqueue((owner, name, step));
	}

	internal static void Tick()
	{
		if (Steps.Count == 0 || !GameEventSources.Landed)
		{
			return;
		}
		var (text, text2, action) = Steps.Dequeue();
		try
		{
			action();
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-landing-step-failed", "The landing step " + text + "/" + text2 + " failed: " + ex);
		}
	}
}
