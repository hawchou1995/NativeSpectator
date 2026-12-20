using System;
using System.Collections.Generic;
using System.Globalization;
using CellMenu;
using ForgeCore;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class KeyBindSettings
{
	private sealed class KeyRows : PageRows
	{
		internal override PageBuilder Builder => PageBuilder.KeyMapping;

		internal override eSettingsSubMenuId Page => eSettingsSubMenuId.KeyMap;

		internal override string Owner => "the mods' key actions";

		internal override void Append(CM_ScrollWindow window, Il2CppSystem.Collections.Generic.List<iScrollWindowContent> content)
		{
			AddRows(window, content);
		}

		internal override void PageReset()
		{
			KeyBinds.ResetAll();
		}

		internal override void Update()
		{
			KeyBindSettings.Update();
		}
	}

	private sealed class Row
	{
		internal CM_SettingsItem Item;

		internal KeyBox Box;

		internal int Action = -1;

		internal string Group = "";

		internal string Mod = "";

		internal RouteKey Route;

		internal string Tip = "";

		internal MenuItemTooltip? Tooltip;

		internal bool TooltipTried;
	}

	private struct KeyBox
	{
		internal TextMeshPro? Text;

		internal SpriteRenderer? Background;

		internal Color Active;

		internal Color Idle;
	}

	internal static readonly PageRows Group = new KeyRows();

	private static readonly KeyMode[] Modes = new KeyMode[5]
	{
		KeyMode.Press,
		KeyMode.Release,
		KeyMode.Tap,
		KeyMode.Hold,
		KeyMode.Double
	};

	private static readonly System.Collections.Generic.List<Row> Rows = new System.Collections.Generic.List<Row>();

	private static readonly System.Collections.Generic.List<(CM_SettingsItem Row, CM_SettingKeyBindingField Field)> GameRows = new System.Collections.Generic.List<(CM_SettingsItem, CM_SettingKeyBindingField)>();

	private static readonly System.Collections.Generic.Dictionary<(InputAction, bool), string> GameNames = new System.Collections.Generic.Dictionary<(InputAction, bool), string>();

	private static readonly System.Collections.Generic.List<(string Action, string Key, bool Button)> Game = new System.Collections.Generic.List<(string, string, bool)>();

	private static readonly System.Collections.Generic.List<int> Others = new System.Collections.Generic.List<int>();

	private static readonly System.Collections.Generic.List<string> GameHits = new System.Collections.Generic.List<string>();

	private static CM_ScrollWindow? _window;

	private static CM_PageBase? _page;

	private static Row? _capturing;

	private static bool _lateReported;

	private static int _builtCount = -1;

	private static int _shownVersion = -1;

	private static int _doneFrame = -1;

	private static string _shownLanguage = "";

	private static float _nextGameRead;

	private static Row? _editing;

	private static MenuCanvas? _editCanvas;

	private static float _editY;

	private static readonly System.Collections.Generic.List<(Rect Box, Action Press)> EditHits = new System.Collections.Generic.List<(Rect, Action)>();

	private static void Update()
	{
		if (_window == null || _window.WasCollected)
		{
			return;
		}
		try
		{
			if (_builtCount >= 0 && _builtCount != KeyBinds.Book.Count && !_lateReported)
			{
				_lateReported = true;
				Plugin.Error("ui-key-action-s-were-added", "Key action(s) were added after the game built its settings page and are not listed there (" + (KeyBinds.Book.Count - _builtCount) + " of " + KeyBinds.Book.Count + "); register key actions in the package's Load. They keep their saved keys (HawChow.NativeSpectator.Core.keys.cfg).");
			}
			if (Rows.Count != 0)
			{
				if (_capturing != null)
				{
					Capture();
				}
				bool activeInHierarchy = _window.gameObject.activeInHierarchy;
				if (_editing != null && (!activeInHierarchy || _editing.Item == null || _editing.Item.WasCollected || Math.Abs(RowY(_editing) - _editY) > 0.5f))
				{
					CloseEditor();
				}
				float unscaledTime = Frame.UnscaledTime;
				bool flag = activeInHierarchy && unscaledTime >= _nextGameRead;
				if (flag)
				{
					_nextGameRead = unscaledTime + 1f;
				}
				if (flag || _shownVersion != KeyBinds.Book.Version || _shownLanguage != UITexts.Language)
				{
					Refresh(flag);
				}
				if (activeInHierarchy)
				{
					Tooltips();
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-key-settings-rows-failed-update", "The key settings rows failed to update: " + ex);
		}
	}

	private static void AddRows(CM_ScrollWindow window, Il2CppSystem.Collections.Generic.List<iScrollWindowContent> content)
	{
		Reset();
		_window = window;
		_page = window.GetComponentInParent<CM_PageBase>();
		_builtCount = KeyBinds.Book.Count;
		CM_SettingsItem template = null;
		for (int i = 0; i < content.Count; i++)
		{
			CM_SettingsItem cM_SettingsItem = content[i]?.TryCast<CM_SettingsItem>();
			CM_SettingKeyBindingField cM_SettingKeyBindingField = ((cM_SettingsItem == null) ? null : cM_SettingsItem.GetComponentInChildren<CM_SettingKeyBindingField>(includeInactive: true));
			if (!(cM_SettingsItem == null) && !(cM_SettingKeyBindingField == null))
			{
				if ((object)template == null)
				{
					template = cM_SettingsItem;
				}
				GameRows.Add((cM_SettingsItem, cM_SettingKeyBindingField));
			}
		}
		if (_builtCount == 0)
		{
			return;
		}
		if (template == null)
		{
			Plugin.Error("ui-games-keyboard-key-page", "The game's keyboard key page has no key row to copy; the mods' key actions are not listed and keep their saved keys (HawChow.NativeSpectator.Core.keys.cfg).");
			return;
		}
		System.Collections.Generic.List<int> order = new System.Collections.Generic.List<int>();
		for (int j = 0; j < KeyBinds.Book.Count; j++)
		{
			order.Add(j);
		}
		order.Sort(delegate(int a, int b)
		{
			KeyBindBook.Entry entry2 = KeyBinds.Book[a];
			KeyBindBook.Entry entry3 = KeyBinds.Book[b];
			int num = string.CompareOrdinal(entry2.Mod, entry3.Mod);
			if (num == 0)
			{
				num = string.CompareOrdinal(entry2.GroupKey, entry3.GroupKey);
			}
			return (num == 0) ? a.CompareTo(b) : num;
		});
		SettingsPages.CopyRows(Group, template, "ForgeUI.KeyRows", content, delegate(Transform holder)
		{
			Rows.Add(Copy(template, holder, -1, "", ""));
			string text = null;
			string text2 = null;
			foreach (int item in order)
			{
				KeyBindBook.Entry entry = KeyBinds.Book[item];
				if (entry.Mod != text || entry.GroupKey != text2)
				{
					text = entry.Mod;
					text2 = entry.GroupKey;
					Rows.Add(Copy(template, holder, -1, text, text2));
				}
				Rows.Add(Copy(template, holder, item, entry.Mod, entry.GroupKey));
			}
			return Rows.ConvertAll((Row row) => row.Item);
		});
		_shownVersion = -1;
	}

	private static Row Copy(CM_SettingsItem template, Transform holder, int action, string mod, string group)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(template.gameObject, holder);
		gameObject.name = ((action < 0) ? ("ForgeUI.KeyGroup." + mod + "." + group) : ("ForgeUI.Key." + KeyBinds.Book[action].FullId));
		NativeUi.StripLocalization(gameObject);
		CM_SettingsItem component = gameObject.GetComponent<CM_SettingsItem>();
		MenuScreen.NoTooltip(component);
		Row row = new Row
		{
			Item = component,
			Action = action,
			Mod = mod,
			Group = group
		};
		CM_SettingKeyBindingField componentInChildren = gameObject.GetComponentInChildren<CM_SettingKeyBindingField>(includeInactive: true);
		GameObject gameObject2 = ((componentInChildren == null) ? null : componentInChildren.gameObject);
		if (componentInChildren != null)
		{
			row.Box = new KeyBox
			{
				Text = componentInChildren.m_valueText,
				Background = componentInChildren.m_background,
				Active = componentInChildren.m_bgActive,
				Idle = componentInChildren.m_bgNotActive
			};
			foreach (Collider2D component2 in componentInChildren.GetComponents<Collider2D>())
			{
				UnityEngine.Object.DestroyImmediate(component2);
			}
			UnityEngine.Object.DestroyImmediate(componentInChildren);
		}
		if (action < 0)
		{
			if (component.m_inputAlign != null)
			{
				component.m_inputAlign.gameObject.SetActive(value: false);
			}
			else if (gameObject2 != null)
			{
				gameObject2.SetActive(value: false);
			}
			row.Box = default(KeyBox);
		}
		row.Route = Input.Route(component, delegate
		{
			Press(row);
		}, null);
		return row;
	}

	private static void Reset()
	{
		if (_capturing != null)
		{
			KeyBinds.Capture.Stop();
			_capturing = null;
		}
		CloseEditor();
		foreach (Row row in Rows)
		{
			Input.Unroute(row.Route);
		}
		Rows.Clear();
		GameRows.Clear();
		GameNames.Clear();
		Game.Clear();
		_window = null;
		_page = null;
		_builtCount = -1;
		_lateReported = false;
	}

	private static void Press(Row row)
	{
		if (row.Action < 0 || Time.frameCount == _doneFrame)
		{
			return;
		}
		Vector2? vector = Cursor(row.Item.transform);
		Rect r = Chip(row);
		if (!vector.HasValue || r.Width() <= 0f || vector.Value.x >= r.XMin() - r.Height() * 0.25f)
		{
			if (_editing != null && _editing != row)
			{
				CloseEditor();
			}
			Read(row);
			return;
		}
		if (_capturing != null)
		{
			Stop(_capturing);
		}
		if (_editing != row)
		{
			OpenEditor(row);
			return;
		}
		foreach (var (r2, action) in EditHits)
		{
			if (!(vector.Value.x < r2.XMin()) && !(vector.Value.x > r2.XMax()) && !(vector.Value.y < r2.YMin()) && !(vector.Value.y > r2.YMax()))
			{
				action();
				DrawEditor();
				return;
			}
		}
		CloseEditor();
	}

	private static Vector2? Cursor(Transform space)
	{
		CM_Cursor cM_Cursor = ((_page == null || _page.WasCollected) ? null : _page.m_cursor);
		if (cM_Cursor == null)
		{
			return null;
		}
		Vector3 vector = space.InverseTransformPoint(cM_Cursor.transform.position);
		return new Vector2(vector.x, vector.y);
	}

	private static Rect Chip(Row row)
	{
		SpriteRenderer background = row.Box.Background;
		if (background == null || background.WasCollected)
		{
			return default(Rect);
		}
		Bounds bounds = background.bounds;
		Transform transform = row.Item.transform;
		Vector3 vector = transform.InverseTransformPoint(bounds.min);
		Vector3 vector2 = transform.InverseTransformPoint(bounds.max);
		return Rect.MinMaxRect(Math.Min(vector.x, vector2.x), Math.Min(vector.y, vector2.y), Math.Max(vector.x, vector2.x), Math.Max(vector.y, vector2.y));
	}

	private static void Read(Row row)
	{
		if (_capturing != null && _capturing != row)
		{
			Show(_capturing, reading: false);
		}
		_capturing = row;
		KeyBinds.BeginCapture();
		Show(row, reading: true);
	}

	private static void Capture()
	{
		Row capturing = _capturing;
		if (capturing.Item == null || capturing.Item.WasCollected || !capturing.Item.gameObject.activeInHierarchy)
		{
			Stop(capturing);
			return;
		}
		switch (KeyBinds.StepCapture())
		{
		case KeyCapture.Result.Bound:
			KeyBinds.Set(capturing.Action, KeyBinds.Capture.Chord);
			Stop(capturing);
			break;
		case KeyCapture.Result.Cleared:
			KeyBinds.Set(capturing.Action, KeyChord.None);
			Stop(capturing);
			break;
		case KeyCapture.Result.Cancelled:
			Stop(capturing);
			break;
		}
	}

	private static void Stop(Row row)
	{
		KeyBinds.Capture.Stop();
		_capturing = null;
		_doneFrame = Time.frameCount;
		if (row.Item != null && !row.Item.WasCollected)
		{
			Show(row, reading: false);
		}
	}

	private static void Show(Row row, bool reading)
	{
		KeyBox box = row.Box;
		if (box.Background != null && !box.Background.WasCollected)
		{
			box.Background.color = (reading ? box.Active : box.Idle);
		}
		if (!(box.Text == null) && !box.Text.WasCollected)
		{
			box.Text.richText = true;
			box.Text.color = (reading ? MenuLook.Amber : MenuLook.Text);
			string text = KeyBinds.Display(KeyBinds.Book[row.Action].Effective);
			NativeUi.SetText(box.Text, reading ? UIKit.Mod("HawChow.NativeSpectator.Core").Text("keys.press") : ((Clashes(row.Action, null) > 0) ? ("<color=#" + MenuLook.Hex(UIKitColors.Alert) + ">!</color> " + text) : text));
		}
	}

	private static void OpenEditor(Row row)
	{
		CloseEditor();
		TextMeshPro title = row.Item.m_title;
		SpriteRenderer background = row.Box.Background;
		if (!(title == null) && !(background == null))
		{
			_editing = row;
			_editY = RowY(row);
			_editCanvas = new MenuCanvas(row.Item.transform, "ForgeUI.KeyOptions", background, title, MenuCanvas.TopOrder(row.Item) + 1);
			NativeUi.SetText(title, "");
			DrawEditor();
		}
	}

	private static float RowY(Row row)
	{
		if (!(_window == null) && !_window.WasCollected)
		{
			return _window.transform.InverseTransformPoint(row.Item.transform.position).y;
		}
		return 0f;
	}

	private static void CloseEditor()
	{
		if (_editing != null)
		{
			_editCanvas?.Destroy();
			_editCanvas = null;
			_editing = null;
			EditHits.Clear();
			_shownVersion = -1;
		}
	}

	private static void DrawEditor()
	{
		Row editing = _editing;
		MenuCanvas editCanvas = _editCanvas;
		if (editing == null || editCanvas == null || !editCanvas.Alive)
		{
			return;
		}
		int index = editing.Action;
		KeyBindBook.Entry entry = KeyBinds.Book[index];
		UIKitMod uIKitMod = UIKit.Mod("HawChow.NativeSpectator.Core");
		Rect r = MenuCanvas.BoxIn(editing.Item.transform, editing.Item.GetComponent<BoxCollider2D>() ?? editing.Item.GetComponentInChildren<BoxCollider2D>(includeInactive: true), default(Rect));
		Rect r2 = Chip(editing);
		float num = r.Height();
		float num2 = r.CenterY();
		float num3 = num * 0.34f;
		if (num <= 0f)
		{
			return;
		}
		float num4 = r.XMin() + num * 0.4f;
		float num5 = ((r2.Width() > 0f) ? r2.XMin() : r.XMax()) - num * 0.4f;
		EditHits.Clear();
		editCanvas.Begin();
		editCanvas.Rect(Rect.MinMaxRect(r.XMin() + 2f, r.YMin() + num * 0.16f, r.XMin() + 6f, r.YMax() - num * 0.16f), MenuLook.Amber);
		float num6 = (num5 - num4) * 0.3f;
		editCanvas.Text(RichText.Plain(UIKit.Mod(editing.Mod).Texts.Text(entry.NameKey)), num4, num2, num3, MenuLook.Line, HudAlign.Left, num6);
		System.Collections.Generic.List<KeyMode> modes = new System.Collections.Generic.List<KeyMode>();
		KeyMode[] modes2 = Modes;
		foreach (KeyMode keyMode in modes2)
		{
			if (KeyModeSet.Allows(entry.Allowed, keyMode))
			{
				modes.Add(keyMode);
			}
		}
		bool flag = KeyModeSet.Defers(entry.Mode) || entry.Mode == KeyMode.Double;
		bool flag2 = SharesGameButton(index);
		float num7 = num * 0.4f;
		float num8 = num4 + num6 + num7;
		float num9 = num * 0.56f;
		float y = num2 - num9 / 2f;
		float val = (float)modes.Count + (flag ? 1f : 0f) + (flag2 ? 2f : 0f);
		float num10 = Math.Max(0f, num5 - num8 - num7 * (float)((flag ? 1 : 0) + (flag2 ? 1 : 0))) / Math.Max(1f, val);
		if (modes.Count > 1)
		{
			System.Collections.Generic.List<string> options = modes.ConvertAll((KeyMode m) => ModeWord(m));
			UIChoice choice = new UIChoice("", options, () => modes.IndexOf(KeyBinds.Book[index].Mode), delegate(int i)
			{
				KeyBinds.SetMode(index, modes[i]);
			});
			Rect r3 = new Rect(num8, y, num10 * (float)modes.Count, num9);
			MenuControlLook.Plates(editCanvas, r3, choice, focus: true, num3 * 0.9f);
			float num11 = (r3.Width() - num9 / 6f * (float)(modes.Count - 1)) / (float)modes.Count;
			for (int k = 0; k < modes.Count; k++)
			{
				int pick = k;
				EditHits.Add((new Rect(num8 + (float)k * (num11 + num9 / 6f), y, num11, num9), delegate
				{
					choice.SetValue(pick);
				}));
			}
		}
		num8 += num10 * (float)modes.Count + num7;
		if (flag)
		{
			float num12 = ((entry.Mode == KeyMode.Double) ? KeyBinds.Book.WindowOf(index) : KeyBinds.Book.HoldOf(index));
			Rect rect = new Rect(num8, y, num10, num9);
			Plate(editCanvas, rect, uIKitMod.Text("keys.seconds", num12.ToString("0.##", CultureInfo.InvariantCulture)), on: false, num3 * 0.9f);
			EditHits.Add((rect, delegate
			{
				if (KeyBinds.Book[index].Mode == KeyMode.Double)
				{
					KeyBinds.CycleWindow(index);
				}
				else
				{
					KeyBinds.CycleHold(index);
				}
			}));
			num8 += num10 + num7;
		}
		if (flag2)
		{
			Rect rect2 = new Rect(num8, y, num10 * 2f, num9);
			Plate(editCanvas, rect2, uIKitMod.Text("keys.game.chip"), entry.WithGame, num3 * 0.9f);
			EditHits.Add((rect2, delegate
			{
				KeyBinds.ToggleWithGame(index);
			}));
		}
		editCanvas.End();
	}

	private static void Plate(MenuCanvas c, Rect box, string text, bool on, float size)
	{
		float cut = box.Height() * 0.2f;
		c.Plate(box, cut, on ? MenuLook.Faded(MenuLook.Amber, 0.9f) : MenuLook.Bay);
		c.Frame(box, cut, on ? MenuLook.Amber : MenuLook.LineMid);
		c.Text(text, box.CenterX(), box.CenterY(), size, on ? MenuLook.Ink : MenuLook.Text, HudAlign.Centre, box.Width() - 6f);
	}

	private static string ModeWord(KeyMode mode)
	{
		return UIKit.Mod("HawChow.NativeSpectator.Core").Text("keys.mode." + mode.ToString().ToLowerInvariant());
	}

	private static bool SharesGameButton(int action)
	{
		if (!KeyBinds.Book.CanHandBack(action))
		{
			return false;
		}
		string key = KeyBinds.Book[action].Effective.Key;
		foreach (var item2 in Game)
		{
			string item = item2.Key;
			if (item2.Button && string.Equals(item, key, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static int Clashes(int action, System.Collections.Generic.List<string>? names)
	{
		int result = KeyBinds.Book.Conflicts(action, Others) + KeyBinds.Book.GameConflicts(action, Game, GameHits);
		if (names == null)
		{
			return result;
		}
		foreach (int other in Others)
		{
			names.Add(RichText.Plain(UIKit.Mod(KeyBinds.Book[other].Mod).Texts.Text(KeyBinds.Book[other].NameKey)));
		}
		foreach (string gameHit in GameHits)
		{
			names.Add(RichText.Plain(gameHit));
		}
		return result;
	}

	private static string GameName(InputAction action, bool negative)
	{
		if (GameNames.TryGetValue((action, negative), out string value))
		{
			return value;
		}
		string text = action.ToString();
		try
		{
			string keyBindingTitle = CellSettingGlobals.GetKeyBindingTitle(action, negative);
			if (!string.IsNullOrWhiteSpace(keyBindingTitle) && !string.Equals(keyBindingTitle, text, StringComparison.OrdinalIgnoreCase))
			{
				return keyBindingTitle;
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("ui-key-action-title-unread", "The game has no settings title for its action " + text + "; its name is shown as words: " + ex.Message);
		}
		return KeyNames.Words(text);
	}

	private static string Tooltip(UIKitMod ui, int action, Row row)
	{
		KeyBindBook.Entry entry = KeyBinds.Book[action];
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
		if (Clashes(action, list2) > 0)
		{
			list.Add(ui.Text("keys.conflict", string.Join(", ", list2)));
		}
		if (UIKit.Mod(row.Mod).Texts.TryText(entry.NameKey + ".tip", out string text))
		{
			list.Add(RichText.Plain(text));
		}
		if (KeyModeSet.Defers(entry.Mode) || entry.Mode == KeyMode.Double)
		{
			float num = ((entry.Mode == KeyMode.Double) ? KeyBinds.Book.WindowOf(action) : KeyBinds.Book.HoldOf(action));
			list.Add(ui.Text("keys.detail", ModeWord(entry.Mode), ui.Text("keys.seconds", num.ToString("0.##", CultureInfo.InvariantCulture))));
		}
		if (SharesGameButton(action))
		{
			System.Collections.Generic.List<string> list3 = list;
			string key = ((!entry.WithGame) ? (entry.Mode switch
			{
				KeyMode.Hold => "keys.game.hint.hold",
				KeyMode.Double => "keys.game.hint.double",
				_ => "keys.game.hint.tap",
			}) : "keys.game.hint.both");
			list3.Add(ui.Text(key));
		}
		return string.Join(" ", list);
	}

	private static void Refresh(bool readGame)
	{
		_shownVersion = KeyBinds.Book.Version;
		_shownLanguage = UITexts.Language;
		if (readGame || Game.Count == 0)
		{
			GameNames.Clear();
			foreach (var (cM_SettingsItem, cM_SettingKeyBindingField) in GameRows)
			{
				if (!cM_SettingsItem.WasCollected && !cM_SettingKeyBindingField.WasCollected && cM_SettingKeyBindingField.m_data != null && cM_SettingsItem.m_title != null)
				{
					GameNames[(cM_SettingKeyBindingField.m_data.action, cM_SettingKeyBindingField.m_isNegCompOfTwoAxisValue)] = cM_SettingsItem.m_title.text;
				}
			}
			Game.Clear();
			foreach (GameKeys.Binding item in GameKeys.All())
			{
				Game.Add((GameName(item.Action, item.Negative), item.Key.ToString(), item.Button));
			}
		}
		UIKitMod uIKitMod = UIKit.Mod("HawChow.NativeSpectator.Core");
		string text = "<color=#" + MenuLook.Hex(MenuLook.Dim) + "><size=75%>";
		foreach (Row row in Rows)
		{
			if (row.Item == null || row.Item.WasCollected || row.Item.m_title == null)
			{
				continue;
			}
			if (row.Action < 0)
			{
				string value = ((row.Mod.Length == 0) ? (uIKitMod.Text("keys.forge").ToUpperInvariant() + "    " + text + uIKitMod.Text("keys.edit") + "</size></color>") : ((row.Group.Length > 0) ? UIKit.Mod(row.Mod).Texts.Text(row.Group) : row.Mod).ToUpperInvariant());
				NativeUi.SetText(row.Item.m_title, value);
				continue;
			}
			KeyBindBook.Entry entry = KeyBinds.Book[row.Action];
			row.Tip = Tooltip(uIKitMod, row.Action, row);
			if (row == _editing)
			{
				DrawEditor();
			}
			else
			{
				string text2 = RichText.Plain(UIKit.Mod(row.Mod).Texts.Text(entry.NameKey));
				if (entry.Mode != 0)
				{
					text2 = text2 + "   " + text + ModeWord(entry.Mode) + "</size></color>";
				}
				NativeUi.SetText(row.Item.m_title, text2);
			}
			if (row != _capturing)
			{
				Show(row, reading: false);
			}
		}
	}

	private static void Tooltips()
	{
		foreach (Row row in Rows)
		{
			if (row.Action < 0 || row.Item == null || row.Item.WasCollected)
			{
				continue;
			}
			bool flag = row.Item.m_isHovering && row != _capturing && row != _editing;
			if (row.Tooltip == null)
			{
				if (!flag || row.TooltipTried || row.Tip.Length == 0)
				{
					continue;
				}
				row.TooltipTried = true;
				row.Tooltip = MenuItemTooltip.On(row.Item, (Rect box) => new Rect(box.XMin(), box.YMin() - box.Height() * 3f, box.Width(), box.Height() * 7f));
				if (row.Tooltip == null)
				{
					continue;
				}
			}
			row.Tooltip.Show(row.Tip, flag);
		}
	}
}
