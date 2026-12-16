using System;
using ForgeCore;
using Il2CppSystem.Collections.Generic;

namespace ForgeUI;

public sealed class GamePickups
{
	private const int Max = 8;

	private const float Every = 0.1f;

	private readonly IntPtr[] _items = new IntPtr[8];

	private readonly string[] _texts = new string[8];

	private float _next;

	public int Version { get; private set; }

	public int Count { get; private set; }

	public event Action? Changed;

	internal GamePickups()
	{
		for (int i = 0; i < 8; i++)
		{
			_texts[i] = "";
		}
	}

	public string Text(int index)
	{
		if ((uint)index >= (uint)Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return _texts[index];
	}

	internal void Tick()
	{
		float unscaledTime = Frame.UnscaledTime;
		if (unscaledTime < _next)
		{
			return;
		}
		_next = unscaledTime + 0.1f;
		try
		{
			List<GUIPickUp> list = GuiManager.PlayerLayer?.m_pickUpList;
			int num = ((list != null) ? Math.Min(list.Count, 8) : 0);
			bool flag = num != Count;
			for (int i = 0; i < num; i++)
			{
				GUIPickUp gUIPickUp = list[i];
				IntPtr intPtr = ((gUIPickUp != null) ? gUIPickUp.Pointer : IntPtr.Zero);
				if (!(intPtr == _items[i]) || flag)
				{
					if (intPtr != _items[i])
					{
						flag = true;
					}
					_items[i] = intPtr;
				}
			}
			if (!flag)
			{
				return;
			}
			for (int j = 0; j < num; j++)
			{
				_texts[j] = list[j]?.pickUpText ?? "";
			}
			for (int k = num; k < Count; k++)
			{
				_items[k] = IntPtr.Zero;
				_texts[k] = "";
			}
			Count = num;
			Version++;
			try
			{
				this.Changed?.Invoke();
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-pick-up-listener-failed", "A pick-up listener failed: " + ex);
			}
		}
		catch (Exception ex2)
		{
			Plugin.Error("ui-reading-pick-up-messages-failed", "Reading the pick-up messages failed: " + ex2);
		}
	}
}
