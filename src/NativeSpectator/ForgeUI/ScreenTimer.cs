using System;
using UnityEngine;

namespace ForgeUI;

public sealed class ScreenTimer
{
	private sealed class Borrow
	{
		internal readonly PUI_ObjectiveTimer Timer;

		private readonly string _originalTitle;

		private readonly string _originalBody;

		private float _lastTimer;

		private int _seconds;

		private string _title = "";

		private string _body = "";

		internal Borrow(PUI_ObjectiveTimer timer)
		{
			Timer = timer;
			_lastTimer = timer.m_lastSetTimer;
			_seconds = timer.m_secondsCounter;
			_originalTitle = timer.m_titleText?.text ?? "";
			_originalBody = timer.m_timerText?.text ?? "";
		}

		internal void Capture(string title, string body)
		{
			_title = title;
			_body = body;
			_lastTimer = Timer.m_lastSetTimer;
			_seconds = Timer.m_secondsCounter;
		}

		internal bool Matches(PlayerGuiLayer? layer)
		{
			if (layer != null && Timer != null && !Timer.WasCollected && layer.m_objectiveTimer == Timer && !layer.TimerOnMainScreenVisible && Timer.m_lastSetTimer == _lastTimer && Timer.m_secondsCounter == _seconds && Timer.m_titleText != null && !Timer.m_titleText.WasCollected && Timer.m_timerText != null && !Timer.m_timerText.WasCollected && string.Equals(Timer.m_titleText.text, _title, StringComparison.Ordinal))
			{
				return string.Equals(Timer.m_timerText.text, _body, StringComparison.Ordinal);
			}
			return false;
		}

		internal void RestoreText()
		{
			if (Matches(GuiManager.Current?.m_playerLayer))
			{
				Timer.UpdateTimerTitle(_originalTitle);
				Timer.m_timerText.SetText(_originalBody);
			}
		}
	}

	private Borrow? _held;

	public bool Holding => _held != null;

	public ScreenTextRefusal Check(bool owned)
	{
		PlayerGuiLayer playerGuiLayer = GuiManager.Current?.m_playerLayer;
		PUI_ObjectiveTimer pUI_ObjectiveTimer = playerGuiLayer?.m_objectiveTimer;
		if (pUI_ObjectiveTimer == null)
		{
			return ScreenTextRefusal.NoLayer;
		}
		if (playerGuiLayer.TimerOnMainScreenVisible || (pUI_ObjectiveTimer.Visible && !owned))
		{
			return ScreenTextRefusal.Busy;
		}
		return ScreenTextRefusal.None;
	}

	public bool Reconcile()
	{
		Borrow held = _held;
		if (held == null)
		{
			return false;
		}
		if (held.Matches(GuiManager.Current?.m_playerLayer))
		{
			return false;
		}
		_held = null;
		return true;
	}

	public ScreenTextRefusal Show(string title, string body, Color? color)
	{
		PUI_ObjectiveTimer pUI_ObjectiveTimer = GuiManager.Current?.m_playerLayer?.m_objectiveTimer;
		if (pUI_ObjectiveTimer == null)
		{
			return ScreenTextRefusal.NoLayer;
		}
		if (pUI_ObjectiveTimer.m_timerText == null)
		{
			if (!color.HasValue)
			{
				return ScreenTextRefusal.NoLayer;
			}
			return ScreenTextRefusal.ColorUnsupported;
		}
		if (_held == null)
		{
			_held = new Borrow(pUI_ObjectiveTimer);
		}
		pUI_ObjectiveTimer.SetTimerActive(value: true, blink: false);
		pUI_ObjectiveTimer.UpdateTimerTitle(title);
		pUI_ObjectiveTimer.SetTimerTextEnabled(enabled: true);
		ScreenTextWrite.Set(pUI_ObjectiveTimer.m_timerText, body, color);
		_held.Capture(title, body);
		return ScreenTextRefusal.None;
	}

	public bool Retext(string title, string body)
	{
		if (!Reconcile())
		{
			Borrow held = _held;
			if (held != null)
			{
				held.Timer.UpdateTimerTitle(title);
				ScreenTextWrite.Set(held.Timer.m_timerText, body, null);
				held.Capture(title, body);
				return true;
			}
		}
		return false;
	}

	public void Hide()
	{
		Borrow held = _held;
		if (held != null)
		{
			_held = null;
			PlayerGuiLayer playerGuiLayer = GuiManager.Current?.m_playerLayer;
			if (held.Matches(playerGuiLayer))
			{
				held.RestoreText();
			}
			else if (held.Timer.WasCollected || playerGuiLayer == null || playerGuiLayer.m_objectiveTimer != held.Timer || playerGuiLayer.TimerOnMainScreenVisible || held.Timer.Visible)
			{
				return;
			}
			held.Timer.SetTimerActive(value: false, blink: false);
		}
	}

	public string? ReadTitle()
	{
		Borrow held = _held;
		if (held == null || !held.Matches(GuiManager.Current?.m_playerLayer))
		{
			return null;
		}
		return held.Timer.m_titleText.text;
	}
}
