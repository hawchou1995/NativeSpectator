using System.Collections.Generic;
using ForgeCore;
using Il2CppSystem.Collections.Generic;
using Player;
using TMPro;

namespace ForgeUI;

public sealed class WeaponListLine
{
	private const float Interval = 0.1f;

	private static readonly System.Collections.Generic.List<WeaponListLine> Claims = new System.Collections.Generic.List<WeaponListLine>();

	private readonly string _name;

	private readonly UITexts? _texts;

	private readonly System.Collections.Generic.HashSet<TextMeshPro> _hidden = new System.Collections.Generic.HashSet<TextMeshPro>(NativeObjects.Identity);

	private readonly System.Collections.Generic.HashSet<TextMeshPro> _renamed = new System.Collections.Generic.HashSet<TextMeshPro>(NativeObjects.Identity);

	private float _next;

	private bool _hide;

	private UIText? _text;

	private string _shown = "";

	public bool Hidden
	{
		get
		{
			return _hide;
		}
		set
		{
			if (!value)
			{
				if (_hide || _hidden.Count > 0)
				{
					Restore();
				}
				_hide = false;
			}
			else
			{
				_hide = true;
				Scan();
			}
		}
	}

	public UIText? Text
	{
		get
		{
			return _text;
		}
		set
		{
			if (value == null)
			{
				if (_text != null || _renamed.Count > 0)
				{
					PutNamesBack();
				}
				_text = null;
			}
			else
			{
				_text = value;
				Scan();
			}
		}
	}

	internal WeaponListLine(string name, UITexts? texts)
	{
		_name = name;
		_texts = texts;
		Claims.Add(this);
	}

	internal static string? RenamedTo(TextMeshPro line)
	{
		foreach (WeaponListLine claim in Claims)
		{
			if (claim._renamed.Contains(line))
			{
				return claim._shown;
			}
		}
		return null;
	}

	private void Scan()
	{
		float unscaledTime = Frame.UnscaledTime;
		if (unscaledTime < _next)
		{
			return;
		}
		_next = unscaledTime + 0.1f;
		Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, PUI_InventoryItem> dictionary = GuiManager.PlayerLayer?.Inventory?.m_inventorySlots;
		if (dictionary == null)
		{
			return;
		}
		string text = _text?.In(_texts) ?? "";
		Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, PUI_InventoryItem>.Enumerator enumerator = dictionary.GetEnumerator();
		while (enumerator.MoveNext())
		{
			TextMeshPro textMeshPro = enumerator.Current.Value?.m_selected_detailedName;
			if (textMeshPro == null || textMeshPro.WasCollected)
			{
				continue;
			}
			string text2 = textMeshPro.text;
			bool flag = _renamed.Contains(textMeshPro);
			bool flag2 = text2 == _name || (flag && text2 == _shown);
			if (_hide)
			{
				if (flag2 && textMeshPro.gameObject.activeSelf)
				{
					textMeshPro.gameObject.SetActive(value: false);
					_hidden.Add(textMeshPro);
				}
				else if (!flag2 && _hidden.Remove(textMeshPro) && !textMeshPro.gameObject.activeSelf)
				{
					textMeshPro.gameObject.SetActive(value: true);
				}
			}
			if (_text == null)
			{
				continue;
			}
			if (flag2)
			{
				if (text2 != text)
				{
					textMeshPro.SetText(text);
					UIKit.Inventory.MarkNamesDirty();
				}
				_renamed.Add(textMeshPro);
			}
			else if (flag)
			{
				_renamed.Remove(textMeshPro);
			}
		}
		_shown = text;
	}

	private void Restore()
	{
		foreach (TextMeshPro item in _hidden)
		{
			if (item != null && !item.WasCollected && !item.gameObject.activeSelf)
			{
				item.gameObject.SetActive(value: true);
			}
		}
		_hidden.Clear();
	}

	private void PutNamesBack()
	{
		foreach (TextMeshPro item in _renamed)
		{
			if (item != null && !item.WasCollected)
			{
				item.SetText(_name);
			}
		}
		_renamed.Clear();
		_shown = "";
		UIKit.Inventory.MarkNamesDirty();
	}
}
