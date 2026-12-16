using System;
using System.Collections.Generic;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeUI;

internal static class GameKeys
{
	internal readonly struct Binding
	{
		internal readonly InputAction Action;

		internal readonly bool Negative;

		internal readonly KeyCode Key;

		internal readonly bool Button;

		internal Binding(InputAction action, bool negative, KeyCode key, bool button)
		{
			Action = action;
			Negative = negative;
			Key = key;
			Button = button;
		}
	}

	private static readonly List<Binding> Read = new List<Binding>();

	private static float _readAt = float.NegativeInfinity;

	internal static int Version { get; private set; }

	internal static List<Binding> All()
	{
		float unscaledTime = Frame.UnscaledTime;
		if (unscaledTime - _readAt < 1f && Read.Count > 0)
		{
			return Read;
		}
		_readAt = unscaledTime;
		Read.Clear();
		Version = 17;
		try
		{
			Il2CppReferenceArray<InputMapData> il2CppReferenceArray = InputMapper.Current?.m_currentKeyMouseMap;
			if (il2CppReferenceArray == null)
			{
				return Read;
			}
			for (int i = 0; i < il2CppReferenceArray.Length; i++)
			{
				InputMapData inputMapData = il2CppReferenceArray[i];
				if (inputMapData != null)
				{
					if (inputMapData.type == InputType.AxisTwoInput)
					{
						Add(inputMapData.action, negative: false, inputMapData.axisPosIsMouseButton ? Mouse(inputMapData.axisPosMouseButtonIndex) : inputMapData.axisPosKeycode, button: false);
						Add(inputMapData.action, negative: true, inputMapData.axisNegIsMouseButton ? Mouse(inputMapData.axisNegMouseButtonIndex) : inputMapData.axisNegKeycode, button: false);
					}
					else if (inputMapData.device == InputMapperDevice.Keyboard)
					{
						Add(inputMapData.action, negative: false, inputMapData.keycode, inputMapData.type == InputType.Button);
					}
					else if (inputMapData.device == InputMapperDevice.Mouse)
					{
						Add(inputMapData.action, negative: false, Mouse(inputMapData.mouseButtonIndex), inputMapData.type == InputType.Button);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-games-key-bindings", "The game's key bindings could not be read: " + ex);
		}
		return Read;
	}

	private static KeyCode Mouse(int index)
	{
		if (index < 0 || index > 6)
		{
			return KeyCode.None;
		}
		return (KeyCode)(323 + index);
	}

	private static void Add(InputAction action, bool negative, KeyCode key, bool button)
	{
		if (key != 0)
		{
			Read.Add(new Binding(action, negative, key, button));
		}
		Version = Version * 31 + (int)action * 7 + (int)key * 3 + (button ? 1 : 0);
	}

	internal static KeyCode Of(InputAction action, bool negative)
	{
		List<Binding> list = All();
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].Action == action && list[i].Negative == negative)
			{
				return list[i].Key;
			}
		}
		return KeyCode.None;
	}
}
