using System;
using GameData;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class ScreenMessage
{
	public const float DefaultSeconds = 6f;

	private readonly IntPtr _widget;

	private readonly IntPtr _disableCoroutine;

	private string _text;

	public string Text => _text;

	public static bool Available => (object)WorldEventManager.Current != null;

	private ScreenMessage(string text, IntPtr widget, IntPtr disableCoroutine)
	{
		_text = text;
		_widget = widget;
		_disableCoroutine = disableCoroutine;
	}

	public static ScreenMessage? Show(string text, float? seconds)
	{
		WardenObjectiveEventData wardenObjectiveEventData = new WardenObjectiveEventData
		{
			Type = eWardenObjectiveEventType.None
		};
		wardenObjectiveEventData.Condition = new WorldEventConditionPair
		{
			ConditionIndex = -1
		};
		wardenObjectiveEventData.WardenIntel = GameText.Localized(text);
		if (seconds.HasValue)
		{
			float valueOrDefault = seconds.GetValueOrDefault();
			wardenObjectiveEventData.Duration = valueOrDefault;
		}
		WorldEventManager.ExecuteEvent(wardenObjectiveEventData);
		return Capture(text);
	}

	private static ScreenMessage? Capture(string text)
	{
		PUI_WardenIntel pUI_WardenIntel = GuiManager.Current?.m_playerLayer?.m_wardenIntel;
		TextMeshPro textMeshPro = pUI_WardenIntel?.m_intelText;
		Coroutine coroutine = pUI_WardenIntel?.m_disableCoroutine;
		if (pUI_WardenIntel == null || pUI_WardenIntel.WasCollected || !pUI_WardenIntel.IsVisible || textMeshPro == null || textMeshPro.WasCollected || !string.Equals(textMeshPro.text, text, StringComparison.Ordinal) || coroutine == null || coroutine.WasCollected)
		{
			return null;
		}
		return new ScreenMessage(text, pUI_WardenIntel.Pointer, coroutine.Pointer);
	}

	public string? ReadText()
	{
		if (!Widget(out PUI_WardenIntel _, out TextMeshPro label))
		{
			return null;
		}
		return label.text;
	}

	public bool TrySetText(string text)
	{
		if (!Widget(out PUI_WardenIntel widget, out TextMeshPro label) || !string.Equals(label.text, _text, StringComparison.Ordinal))
		{
			return false;
		}
		if (!string.Equals(text, _text, StringComparison.Ordinal))
		{
			widget.SetIntelText(text);
		}
		_text = text;
		return true;
	}

	private bool Widget(out PUI_WardenIntel? widget, out TextMeshPro? label)
	{
		widget = GuiManager.Current?.m_playerLayer?.m_wardenIntel;
		label = widget?.m_intelText;
		Coroutine coroutine = widget?.m_disableCoroutine;
		if (widget != null && !widget.WasCollected && widget.Pointer == _widget && widget.IsVisible && label != null && !label.WasCollected && coroutine != null && !coroutine.WasCollected)
		{
			return coroutine.Pointer == _disableCoroutine;
		}
		return false;
	}
}
