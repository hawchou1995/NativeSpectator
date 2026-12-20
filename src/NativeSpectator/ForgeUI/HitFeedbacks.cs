using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal static class HitFeedbacks
{
	private static readonly Dictionary<string, HitFeedback> Registered = new Dictionary<string, HitFeedback>(StringComparer.Ordinal);

	private static readonly ScopeSwitches<HitFeedback> Scopes = new ScopeSwitches<HitFeedback>();

	private static ConfigEntry<bool>? _enabled;

	private static HitFeedbackView? _view;

	internal static HitFeedbackBook Book { get; private set; } = new HitFeedbackBook(8);

	internal static HitFeedbackStyle? Live
	{
		get
		{
			HitFeedback current = Scopes.Current;
			if (current != null)
			{
				ConfigEntry<bool> enabled = _enabled;
				if (enabled != null && enabled.Value)
				{
					return current.Style;
				}
			}
			return null;
		}
	}

	internal static bool WantsLocalHits => Live?.LocalHits ?? false;

	private static int CurrentFrame => Time.frameCount;

	internal static HitFeedback? Add(HitFeedback feedback)
	{
		if (Registered.ContainsKey(feedback.Id))
		{
			Plugin.Error("ui-hit-feedback-not-added-name-already", feedback.Id + ": hit feedback not added: the name is already taken.");
			return null;
		}
		LocalHits.Ensure();
		if (_enabled == null)
		{
			_enabled = Settings.Bind("HawChow.NativeSpectator.Core", "HitFeedback", "Enabled", value: true, "Shows the damage numbers, hit marker and kill marks that mods such as Forge Frames switch on. Turn off to hide them in every mod.");
		}
		if (_view == null)
		{
			_view = Hud.Add(ModIds.Join("HawChow.NativeSpectator.Core", "HitFeedback"), new HitFeedbackView(), new HudSlot(HudRegion.World));
			if (_view == null)
			{
				return null;
			}
		}
		Registered.Add(feedback.Id, feedback);
		return feedback;
	}

	internal static bool IsOn(HitFeedback feedback)
	{
		return Scopes.IsOn(feedback);
	}

	internal static void SetActive(HitFeedback feedback, bool on)
	{
		if ((!on || Registered.ContainsKey(feedback.Id)) && Scopes.Set(feedback, on))
		{
			HitFeedback current = Scopes.Current;
			if (current == null)
			{
				Book.Clear();
			}
			else
			{
				Restyle(current);
			}
		}
	}

	internal static void Restyle(HitFeedback feedback)
	{
		if (Scopes.Current == feedback)
		{
			HitFeedbackStyle style = feedback.Style;
			if (Book.Numbers.Capacity != style.MaxNumbers)
			{
				Book = new HitFeedbackBook(style.MaxNumbers);
			}
			Book.Numbers.Seconds = style.NumberSeconds;
			Book.Numbers.MergeSeconds = style.MergeSeconds;
		}
	}

	internal static void Remove(HitFeedback feedback)
	{
		SetActive(feedback, on: false);
		if (Registered.TryGetValue(feedback.Id, out HitFeedback value) && value == feedback)
		{
			Registered.Remove(feedback.Id);
		}
	}

	internal static void Pulse(HitKind kind)
	{
		Book.Pulse(kind, Frame.GameTime, CurrentFrame);
	}

	internal static void Number(long key, float amount, HitKind kind, float x, float y, float z, bool world)
	{
		if (!(amount <= 0f) && !float.IsNaN(amount))
		{
			Book.Numbers.Add(key, Frame.GameTime, amount, kind, x, y, z, world);
		}
	}

	internal static void Killed(Vector3 at)
	{
		Book.Killed(Frame.GameTime, at.x, at.y + 0.2f, at.z);
	}

	internal static void LocalHit(long key, float amount, Vector3 at, bool critical)
	{
		if (WantsLocalHits)
		{
			Number(key, amount, critical ? HitKind.Critical : HitKind.Hit, at.x, at.y, at.z, world: true);
			Pulse(critical ? HitKind.Critical : HitKind.Hit);
		}
	}

	internal static bool Adjust(long key, float delta)
	{
		if (WantsLocalHits)
		{
			return Book.Numbers.Adjust(key, delta, HitKind.Hit);
		}
		return false;
	}

	internal static void LocalKill(bool known, Vector3 at)
	{
		if (WantsLocalHits)
		{
			if (known)
			{
				Killed(at);
			}
			Pulse(HitKind.Kill);
		}
	}

	internal static void Critical(long key)
	{
		if (WantsLocalHits)
		{
			Pulse(HitKind.Critical);
			Book.Numbers.Adjust(key, 0f, HitKind.Critical);
		}
	}

	internal static void Clear()
	{
		Book.Clear();
	}
}
