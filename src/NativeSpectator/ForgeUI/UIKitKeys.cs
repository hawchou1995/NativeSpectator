using UnityEngine;

namespace ForgeUI;

public static class UIKitKeys
{
	public static string Name(KeyCode key)
	{
		if (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6)
		{
			string mouseButtonName = CellSettingGlobals.GetMouseButtonName((int)(key - 323));
			if (!string.IsNullOrWhiteSpace(mouseButtonName))
			{
				return mouseButtonName;
			}
		}
		return KeyNames.Readable(key.ToString());
	}

	public static string Binding(InputAction action, string fallback = "")
	{
		string bindingName = InputMapper.GetBindingName(action);
		if (!string.IsNullOrWhiteSpace(bindingName))
		{
			return bindingName;
		}
		return fallback;
	}

	public static bool GameKeyDown(InputAction action, bool negative = false)
	{
		KeyCode keyCode = GameKeys.Of(action, negative);
		if (keyCode != 0)
		{
			return UnityEngine.Input.GetKeyDown(keyCode);
		}
		return false;
	}
}
