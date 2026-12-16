using UnityEngine;

namespace ForgeUI;

public sealed class ScreenProgress
{
	private bool _held;

	public bool Holding => _held;

	public ScreenTextRefusal Check(bool owned)
	{
		InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
		if (interactionLayer == null || interactionLayer.WasCollected)
		{
			return ScreenTextRefusal.NoLayer;
		}
		if (_held && !interactionLayer.MessageVisible)
		{
			_held = false;
		}
		if (owned || (!interactionLayer.MessageVisible && !interactionLayer.MessageTimerVisible))
		{
			return ScreenTextRefusal.None;
		}
		return ScreenTextRefusal.Busy;
	}

	public ScreenTextRefusal Show(string text, float fraction)
	{
		InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
		if (interactionLayer == null || interactionLayer.WasCollected)
		{
			return ScreenTextRefusal.NoLayer;
		}
		interactionLayer.SetMessage(text);
		interactionLayer.MessageVisible = true;
		interactionLayer.SetMessageTimer(Mathf.Clamp01(fraction));
		interactionLayer.MessageTimerVisible = true;
		_held = true;
		return ScreenTextRefusal.None;
	}

	public void Hide()
	{
		if (_held)
		{
			_held = false;
			InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
			if (interactionLayer != null && !interactionLayer.WasCollected)
			{
				interactionLayer.MessageTimerVisible = false;
				interactionLayer.MessageVisible = false;
			}
		}
	}
}
