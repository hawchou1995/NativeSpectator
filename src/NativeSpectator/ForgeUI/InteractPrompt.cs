using UnityEngine;

namespace ForgeUI;

public sealed class InteractPrompt
{
	private bool _timer;

	public string Id { get; }

	public bool IsShown { get; private set; }

	internal InteractPrompt(string id)
	{
		Id = id;
	}

	public void Show(string text, string key = "")
	{
		InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
		if (interactionLayer != null)
		{
			interactionLayer.SetInteractPrompt(text ?? "", key ?? "");
			interactionLayer.InteractPromptVisible = true;
			IsShown = true;
		}
	}

	public void Progress(float fraction)
	{
		InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
		if (interactionLayer == null)
		{
			return;
		}
		if (fraction < 0f)
		{
			if (_timer)
			{
				_timer = false;
				interactionLayer.TimerVisible = false;
			}
		}
		else
		{
			_timer = true;
			interactionLayer.TimerVisible = true;
			interactionLayer.SetTimer(Mathf.Clamp01(fraction));
		}
	}

	public void Hide()
	{
		if (!IsShown)
		{
			return;
		}
		IsShown = false;
		InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
		if (interactionLayer != null)
		{
			interactionLayer.InteractPromptVisible = false;
			if (_timer)
			{
				_timer = false;
				interactionLayer.TimerVisible = false;
			}
		}
	}
}
