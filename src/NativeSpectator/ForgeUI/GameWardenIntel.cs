using System;
using ForgeCore;
using HarmonyLib;
using UnityEngine;

namespace ForgeUI;

public sealed class GameWardenIntel
{
	[PatchGroup(PatchGroup.Intel)]
	[HarmonyPatch(typeof(PlayerGuiLayer), "ShowWardenIntel")]
	private static class Intel
	{
		private static void Postfix(string intel, float duration)
		{
			UIKit.Intel.Show(intel, duration, sub: false);
		}
	}

	private int _frame = -1;

	public int Version { get; private set; }

	public string Text { get; private set; } = "";

	public float Duration { get; private set; }

	public bool IsSubObjective { get; private set; }

	public event Action? Changed;

	internal GameWardenIntel()
	{
	}

	private void Show(string? text, float duration, bool sub)
	{
		if (text == null)
		{
			text = "";
		}
		if (_frame == Time.frameCount && sub && IsSubObjective && Text == text)
		{
			return;
		}
		_frame = Time.frameCount;
		Text = text;
		Duration = duration;
		IsSubObjective = sub;
		Version++;
		try
		{
			this.Changed?.Invoke();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-warden-intel-listener-failed", "A warden intel listener failed: " + ex);
		}
	}

	internal static void Subscribe()
	{
		GameHooks.SubObjectiveShown.After(delegate(IntelMessage message, bool _)
		{
			UIKit.Intel.Show(message.NewText, message.Duration, sub: true);
		});
		GameHooks.PrioritySubObjectiveShown.After(delegate(IntelMessage message, bool _)
		{
			UIKit.Intel.Show(message.NewText, message.Duration, sub: true);
		});
	}
}
