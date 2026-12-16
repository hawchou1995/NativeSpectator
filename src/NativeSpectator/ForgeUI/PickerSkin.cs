using System;
using CellMenu;
using UnityEngine;

namespace ForgeUI;

internal static class PickerSkin
{
	private static bool _clipFailed;

	internal static void Clip(CM_ScrollWindow window)
	{
		if (_clipFailed)
		{
			return;
		}
		try
		{
			UIClipFeeder uiClipFeeder = window.m_uiClipFeeder;
			if (!(uiClipFeeder == null))
			{
				uiClipFeeder.Setup(forceUpdate: true);
				NativeUi.ClipFallbackGlyphs(uiClipFeeder);
			}
		}
		catch (Exception ex)
		{
			_clipFailed = true;
			Plugin.Error("ui-picker-rows-could-not-be-handed", "The picker rows could not be handed to the list's clipping: " + ex);
		}
	}

	internal static Sprite? Picture(Sprite? icon)
	{
		if (!(icon == null))
		{
			return IconSilhouette.Trimmed(icon);
		}
		return null;
	}

	internal static Rect Box(Component item, Rect fallback)
	{
		return MenuCanvas.BoxIn(item.transform, item.GetComponent<BoxCollider2D>() ?? item.GetComponentInChildren<BoxCollider2D>(includeInactive: true), fallback);
	}
}
