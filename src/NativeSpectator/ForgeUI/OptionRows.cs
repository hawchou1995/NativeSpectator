using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using CellMenu;
using ForgeCore;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class OptionRows : PageRows
{
	private sealed class Row
	{
		internal OptionRows Group;

		internal SettingsRow Source;

		internal CM_SettingsItem Item;

		internal TextMeshPro Title;

		internal int Id;

		internal CM_SettingsEnumDropdownButton? Choice;

		internal TextMeshPro? Value;

		internal Il2CppSystem.Collections.Generic.Dictionary<int, string>? Names;

		internal CM_SettingsToggleButton? Toggle;

		internal int Shown = int.MinValue;

		internal bool? ShownEnabled;

		internal string? Hint;

		internal TooltipInfo? Tip;
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_PageSettings), "SetIntValue")]
	private static class PickValue
	{
		[HarmonyPrefix]
		private static bool Prefix(eCellSettingID setting, int value, ref int __result)
		{
			if (ById.TryGetValue((int)setting, out Row value2))
			{
				SettingsRow source = value2.Source;
				SettingsChoice choice = source as SettingsChoice;
				if ((object)choice != null)
				{
					__result = value;
					Run(value2, delegate
					{
						choice.Set(value);
					});
					value2.Group._nextRefresh = 0f;
					return false;
				}
			}
			return true;
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_PageSettings), "ToggleValue")]
	private static class PressToggle
	{
		[HarmonyPrefix]
		private static bool Prefix(eCellSettingID setting, ref bool __result)
		{
			if (ById.TryGetValue((int)setting, out Row value))
			{
				SettingsRow source = value.Source;
				SettingsToggle toggle = source as SettingsToggle;
				if ((object)toggle != null)
				{
					bool on = false;
					Run(value, delegate(Row r)
					{
						on = toggle.Get();
						r.ShownEnabled = null;
						Func<bool>? enabled = toggle.Enabled;
						if (enabled == null || enabled())
						{
							toggle.Set(on = !on);
							r.Shown = (on ? 1 : 0);
						}
					});
					value.Group._nextRefresh = 0f;
					__result = on;
					return false;
				}
			}
			return true;
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_SettingsEnumDropdownButton), "UpdateValueWithSelected")]
	private static class ChoiceShow
	{
		[HarmonyPrefix]
		private static bool Prefix(CM_SettingsEnumDropdownButton __instance)
		{
			return ShowOwn(__instance.Pointer);
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_SettingsToggleButton), "ResetValue")]
	private static class ToggleShow
	{
		[HarmonyPrefix]
		private static bool Prefix(CM_SettingsToggleButton __instance)
		{
			return ShowOwn(__instance.Pointer);
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_SettingsEnumDropdownButton), "CreateAndShowEnumPopup")]
	private static class PopupTitle
	{
		[HarmonyPostfix]
		private static void Postfix(CM_SettingsEnumDropdownButton __instance)
		{
			if (!ByControl.TryGetValue(__instance.Pointer, out Row value))
			{
				return;
			}
			SettingsRow source = value.Source;
			SettingsChoice choice = source as SettingsChoice;
			if ((object)choice != null)
			{
				Run(value, delegate(Row r)
				{
					r.Choice.m_popupWindow?.SetHeader(choice.Title.In(r.Group._mod.Texts));
				});
			}
		}
	}

	private const float RefreshInterval = 0.5f;

	private const float DisabledAlpha = 0.3f;

	private const TooltipPositionType HintPlace = TooltipPositionType.UnderElement;

	private const int FirstId = 1000000;

	private static int _nextId = 1000000;

	private static readonly System.Collections.Generic.Dictionary<int, Row> ById = new System.Collections.Generic.Dictionary<int, Row>();

	private static readonly System.Collections.Generic.Dictionary<IntPtr, Row> ByControl = new System.Collections.Generic.Dictionary<IntPtr, Row>();

	private static readonly int TooltipField = NativeObjects.FieldOffset<CM_PageBase>("m_tooltip");

	private static readonly int HoveringField = NativeObjects.FieldOffset<CM_Item>("m_isHovering");

	private static readonly int NativeField = NativeObjects.FieldOffset<UnityEngine.Object>("m_CachedPtr");

	private readonly UIKitMod _mod;

	private readonly SettingsBlock _block;

	private readonly System.Collections.Generic.IReadOnlyList<SettingsRow> _sources;

	private readonly System.Collections.Generic.List<Row> _rows = new System.Collections.Generic.List<Row>();

	private readonly Action? _onReset;

	private CM_ScrollWindow? _window;

	private CM_PageSettings? _page;

	private int _titlesVersion = -1;

	private float _nextRefresh;

	private bool _showing;

	private bool _hinted;

	private IntPtr _tooltip;

	private Row? _tooltipRow;

	private string? _tooltipText;

	private static CM_SettingsItem? _seenChoiceRow;

	private static CM_SettingsEnumDropdownButton? _seenChoice;

	internal string Id { get; }

	internal override PageBuilder Builder => PageBuilder.Submenu;

	internal override eSettingsSubMenuId Page => PageOf(_block);

	internal override string Owner => "the settings rows " + Id;

	internal OptionRows(UIKitMod mod, string id, SettingsBlock block, System.Collections.Generic.IReadOnlyList<SettingsRow> rows, Action? onReset)
	{
		_mod = mod;
		Id = id;
		_block = block;
		_sources = rows;
		_onReset = onReset;
	}

	internal string Readback()
	{
		if (_window == null || _window.WasCollected)
		{
			return Owner + ": the game has not built the window yet";
		}
		float num = Math.Abs(_window.m_posOffset);
		float windowHeight = _window.m_windowHeight;
		StringBuilder stringBuilder = new StringBuilder(Owner + ": window active=" + _window.gameObject.activeInHierarchy + " shows " + num + ".." + (num + windowHeight) + " of content " + _window.m_contentContainerHeight + ", " + _rows.Count + " of " + _sources.Count + " rows");
		foreach (Row row in _rows)
		{
			CM_SettingsItem item = row.Item;
			stringBuilder.Append("\n  ").Append(row.Source.GetType().Name);
			if (item == null || item.WasCollected)
			{
				stringBuilder.Append(" exists=False");
				continue;
			}
			Vector2 posYStartEnd = item.PosYStartEnd;
			float num2 = Math.Min(Math.Abs(posYStartEnd.x), Math.Abs(posYStartEnd.y));
			float num3 = Math.Max(Math.Abs(posYStartEnd.x), Math.Abs(posYStartEnd.y));
			stringBuilder.Append(" exists=True active=").Append(item.gameObject.activeSelf).Append(" shown=")
				.Append(item.gameObject.activeInHierarchy)
				.Append(" y=")
				.Append(num2)
				.Append("..")
				.Append(num3)
				.Append(" height>0=")
				.Append(num3 - num2 > 0f)
				.Append(" inView=")
				.Append(num3 > num && num2 < num + windowHeight)
				.Append(" text=\"")
				.Append(row.Title.text)
				.Append("\" hint=\"")
				.Append(row.Hint)
				.Append('"');
		}
		return stringBuilder.ToString();
	}

	internal static eSettingsSubMenuId PageOf(SettingsBlock block)
	{
		return block switch
		{
			SettingsBlock.AdvancedGraphics => eSettingsSubMenuId.Video,
			SettingsBlock.Hud => eSettingsSubMenuId.HUD,
			_ => throw new ArgumentOutOfRangeException("block"),
		};
	}

	internal override bool Takes(CM_PageSettings? settings, IntPtr list)
	{
		if (settings == null)
		{
			return false;
		}
		Il2CppSystem.Collections.Generic.List<iSettingsFieldData> list2 = _block switch
		{
			SettingsBlock.AdvancedGraphics => settings.m_settingsAdvancedGraphics,
			SettingsBlock.Hud => settings.m_settingsHUD,
			_ => null,
		};
		if (list2 == null || list2.Pointer != list)
		{
			return false;
		}
		_page = settings;
		return true;
	}

	internal override void Update()
	{
		if (_window == null || _window.WasCollected || _rows.Count == 0)
		{
			return;
		}
		try
		{
			float unscaledTime = Frame.UnscaledTime;
			if (unscaledTime >= _nextRefresh)
			{
				_nextRefresh = unscaledTime + 0.5f;
				_showing = _window.gameObject.activeInHierarchy;
				if (_showing)
				{
					if (_titlesVersion != UITexts.Version)
					{
						Retitle();
					}
					foreach (Row row in _rows)
					{
						Show(row, all: false);
					}
				}
			}
			if (_showing && _hinted)
			{
				FollowTooltip();
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-settings-rows-failed-update", Owner + " failed to update: " + ex);
		}
	}

	private void FollowTooltip()
	{
		IntPtr intPtr = Marshal.ReadIntPtr(_page.Pointer, TooltipField);
		if (intPtr == IntPtr.Zero || Marshal.ReadIntPtr(intPtr, NativeField) == IntPtr.Zero)
		{
			_tooltip = IntPtr.Zero;
			return;
		}
		Row row = null;
		foreach (Row row2 in _rows)
		{
			if (row2.Tip != null && Marshal.ReadByte(row2.Item.Pointer, HoveringField) != 0)
			{
				row = row2;
				break;
			}
		}
		if (row == null)
		{
			if (_tooltip == intPtr)
			{
				UnityEngine.Object.Destroy(new CM_Tooltip(intPtr).gameObject);
			}
			_tooltip = IntPtr.Zero;
		}
		else if (!(_tooltip == intPtr) || _tooltipRow != row || !(_tooltipText == row.Hint))
		{
			new CM_Tooltip(intPtr).SetTooltip(row.Tip);
			IntPtr tooltip = intPtr;
			Row tooltipRow = row;
			string hint = row.Hint;
			_tooltip = tooltip;
			_tooltipRow = tooltipRow;
			_tooltipText = hint;
		}
	}

	internal override void PageReset()
	{
		_onReset?.Invoke();
		foreach (Row row in _rows)
		{
			Show(row, all: true);
		}
	}

	internal static void Seen(Il2CppSystem.Collections.Generic.List<iScrollWindowContent> content)
	{
		if (_seenChoiceRow != null && !_seenChoiceRow.WasCollected && _seenChoice != null && !_seenChoice.WasCollected)
		{
			return;
		}
		for (int i = 0; i < content.Count; i++)
		{
			CM_SettingsItem cM_SettingsItem = content[i]?.TryCast<CM_SettingsItem>();
			if (!(cM_SettingsItem == null))
			{
				CM_SettingsEnumDropdownButton componentInChildren = cM_SettingsItem.GetComponentInChildren<CM_SettingsEnumDropdownButton>(includeInactive: true);
				if ((object)componentInChildren != null && !(componentInChildren == null))
				{
					CM_SettingsEnumDropdownButton seenChoice = componentInChildren;
					_seenChoiceRow = cM_SettingsItem;
					_seenChoice = seenChoice;
					break;
				}
			}
		}
	}

	internal override void Append(CM_ScrollWindow window, Il2CppSystem.Collections.Generic.List<iScrollWindowContent> content)
	{
		Release();
		CM_SettingsItem choiceRow = null;
		CM_SettingsItem toggleRow = null;
		CM_SettingsEnumDropdownButton choice = null;
		CM_SettingsToggleButton toggle = null;
		for (int i = 0; i < content.Count; i++)
		{
			CM_SettingsItem cM_SettingsItem = content[i]?.TryCast<CM_SettingsItem>();
			if (cM_SettingsItem == null)
			{
				continue;
			}
			if (choice == null)
			{
				CM_SettingsEnumDropdownButton componentInChildren = cM_SettingsItem.GetComponentInChildren<CM_SettingsEnumDropdownButton>(includeInactive: true);
				if ((object)componentInChildren != null && componentInChildren != null)
				{
					CM_SettingsItem cM_SettingsItem2 = cM_SettingsItem;
					CM_SettingsEnumDropdownButton cM_SettingsEnumDropdownButton = componentInChildren;
					choice = cM_SettingsEnumDropdownButton;
					choiceRow = cM_SettingsItem2;
					continue;
				}
			}
			if (toggle == null)
			{
				CM_SettingsToggleButton componentInChildren2 = cM_SettingsItem.GetComponentInChildren<CM_SettingsToggleButton>(includeInactive: true);
				if ((object)componentInChildren2 != null && componentInChildren2 != null)
				{
					CM_SettingsItem cM_SettingsItem2 = cM_SettingsItem;
					CM_SettingsToggleButton cM_SettingsToggleButton = componentInChildren2;
					toggle = cM_SettingsToggleButton;
					toggleRow = cM_SettingsItem2;
				}
			}
		}
		if (choice == null && _seenChoiceRow != null && !_seenChoiceRow.WasCollected && _seenChoice != null && !_seenChoice.WasCollected)
		{
			CM_SettingsItem cM_SettingsItem2 = _seenChoiceRow;
			CM_SettingsEnumDropdownButton cM_SettingsEnumDropdownButton = _seenChoice;
			choice = cM_SettingsEnumDropdownButton;
			choiceRow = cM_SettingsItem2;
		}
		CM_SettingsItem cM_SettingsItem3 = toggleRow ?? choiceRow;
		if (cM_SettingsItem3 == null)
		{
			Plugin.Error("ui-settings-block-has-no-row", "The game's " + _block.ToString() + " settings have no dropdown or on/off row to copy; " + Owner + " are not added.");
			return;
		}
		_window = window;
		SettingsPages.CopyRows(this, cM_SettingsItem3, "ForgeUI.OptionRows." + Id, content, delegate(Transform holder)
		{
			foreach (SettingsRow source in _sources)
			{
				SettingsRow settingsRow = source;
				Row row;
				if (!(settingsRow is SettingsChoice))
				{
					if (!(settingsRow is SettingsToggle) || !(toggle != null))
					{
						goto IL_008a;
					}
					row = CopyToggle(toggleRow, toggle, holder, source);
				}
				else
				{
					if (!(choice != null))
					{
						goto IL_008a;
					}
					row = CopyChoice(choiceRow, choice, holder, source);
				}
				goto IL_008d;
				IL_008a:
				row = null;
				goto IL_008d;
				IL_015e:
				bool hinted;
				bool flag;
				_hinted = hinted || flag;
				continue;
				IL_008d:
				Row row2 = row;
				if (row2 == null)
				{
					Plugin.Error("ui-settings-block-has-no-row", "The game's " + _block.ToString() + " settings have no " + ((source is SettingsChoice) ? "dropdown" : "on/off") + " row to copy; a row of " + Owner + " is not added.");
					continue;
				}
				_rows.Add(row2);
				hinted = _hinted;
				if (source is SettingsChoice settingsChoice)
				{
					if (settingsChoice.Hint != null)
					{
						goto IL_0156;
					}
				}
				else if (source is SettingsToggle { Hint: not null })
				{
					goto IL_0156;
				}
				flag = false;
				goto IL_015e;
				IL_0156:
				flag = true;
				goto IL_015e;
			}
			System.Collections.Generic.List<CM_SettingsItem> list = new System.Collections.Generic.List<CM_SettingsItem>();
			foreach (Row row3 in _rows)
			{
				list.Add(row3.Item);
			}
			return list;
		});
		Retitle();
	}

	private Row CopyChoice(CM_SettingsItem template, CM_SettingsEnumDropdownButton game, Transform holder, SettingsRow source)
	{
		CM_SettingsItem cM_SettingsItem = Copy(template, holder, "Choice" + _rows.Count);
		CM_SettingsEnumDropdownButton componentInChildren = cM_SettingsItem.GetComponentInChildren<CM_SettingsEnumDropdownButton>(includeInactive: true);
		Row row = new Row
		{
			Group = this,
			Source = source,
			Item = cM_SettingsItem,
			Title = cM_SettingsItem.m_title,
			Id = _nextId++,
			Choice = componentInChildren,
			Value = componentInChildren.m_currentValue,
			Names = new Il2CppSystem.Collections.Generic.Dictionary<int, string>()
		};
		componentInChildren.m_basePage = game.m_basePage;
		componentInChildren.m_popupWindow = game.m_popupWindow;
		componentInChildren.m_receiver = game.m_receiver;
		componentInChildren.m_settingId = (eCellSettingID)row.Id;
		componentInChildren.m_valuesAndName = row.Names;
		componentInChildren.m_getLocalizations = (Action)delegate
		{
			Run(row, delegate(Row r)
			{
				r.Group.Name(r);
			});
		};
		if (game.m_hasParentCMItem)
		{
			componentInChildren.ParentCMItem = new iCellMenuCursorItem(cM_SettingsItem.Pointer);
		}
		if (game.ID != 0)
		{
			componentInChildren.ID = CM_PageBase.NextCellItemID();
		}
		componentInChildren.m_isSetup = true;
		ById[row.Id] = row;
		ByControl[componentInChildren.Pointer] = row;
		return row;
	}

	private Row CopyToggle(CM_SettingsItem template, CM_SettingsToggleButton game, Transform holder, SettingsRow source)
	{
		CM_SettingsItem cM_SettingsItem = Copy(template, holder, "Toggle" + _rows.Count);
		CM_SettingsToggleButton componentInChildren = cM_SettingsItem.GetComponentInChildren<CM_SettingsToggleButton>(includeInactive: true);
		Row row = new Row
		{
			Group = this,
			Source = source,
			Item = cM_SettingsItem,
			Title = cM_SettingsItem.m_title,
			Id = _nextId++,
			Toggle = componentInChildren
		};
		componentInChildren.m_root = componentInChildren.transform;
		componentInChildren.m_settingId = (eCellSettingID)row.Id;
		componentInChildren.m_receiver = game.m_receiver;
		if (game.m_hasParentCMItem)
		{
			componentInChildren.ParentCMItem = new iCellMenuCursorItem(cM_SettingsItem.Pointer);
		}
		if (game.ID != 0)
		{
			componentInChildren.ID = CM_PageBase.NextCellItemID();
		}
		ById[row.Id] = row;
		ByControl[componentInChildren.Pointer] = row;
		return row;
	}

	private CM_SettingsItem Copy(CM_SettingsItem template, Transform holder, string name)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(template.gameObject, holder);
		gameObject.name = "ForgeUI.Option." + Id + "." + name;
		NativeUi.StripLocalization(gameObject);
		CM_SettingsItem component = gameObject.GetComponent<CM_SettingsItem>();
		SettingsPages.Copies.Add(component.Pointer);
		return component;
	}

	private void Release()
	{
		System.Collections.Generic.List<CM_SettingsItem> list = new System.Collections.Generic.List<CM_SettingsItem>();
		foreach (Row row in _rows)
		{
			ById.Remove(row.Id);
			Component component = ((row.Choice != null) ? ((MonoBehaviour)row.Choice) : ((MonoBehaviour)row.Toggle));
			if (component != null && !component.WasCollected)
			{
				ByControl.Remove(component.Pointer);
			}
			list.Add(row.Item);
		}
		SettingsPages.Drop(_window, list);
		_rows.Clear();
		_window = null;
		_hinted = false;
		IntPtr zero = IntPtr.Zero;
		_tooltip = zero;
		_tooltipRow = null;
	}

	private void Retitle()
	{
		_titlesVersion = UITexts.Version;
		foreach (Row row in _rows)
		{
			SettingsRow source = row.Source;
			if (!(source is SettingsChoice settingsChoice))
			{
				if (source is SettingsToggle settingsToggle)
				{
					NativeUi.SetText(row.Title, settingsToggle.Title.In(_mod.Texts));
				}
			}
			else
			{
				NativeUi.SetText(row.Title, settingsChoice.Title.In(_mod.Texts));
				Name(row);
			}
			Show(row, all: true);
		}
	}

	private void Name(Row row)
	{
		if (row.Names != null && row.Source is SettingsChoice settingsChoice)
		{
			row.Names.Clear();
			for (int i = 0; i < settingsChoice.Options.Count; i++)
			{
				row.Names.Add(i, settingsChoice.Options[i].In(_mod.Texts));
			}
		}
	}

	private void Show(Row row, bool all)
	{
		SettingsRow source = row.Source;
		if (!(source is SettingsChoice settingsChoice))
		{
			if (source is SettingsToggle settingsToggle)
			{
				int num = (settingsToggle.Get() ? 1 : 0);
				bool flag = settingsToggle.Enabled?.Invoke() ?? true;
				if (all || num != row.Shown || flag != row.ShownEnabled)
				{
					row.Shown = num;
					row.ShownEnabled = flag;
					row.Toggle.m_value = num == 1;
					row.Toggle.OnValueUpdate();
					if (row.Toggle.m_text != null)
					{
						row.Toggle.m_text.alpha = (flag ? 1f : 0.3f);
					}
				}
			}
		}
		else
		{
			int num2 = settingsChoice.Get();
			if (all || num2 != row.Shown)
			{
				row.Shown = num2;
				if ((uint)num2 < (uint)settingsChoice.Options.Count)
				{
					NativeUi.SetText(row.Value, settingsChoice.Options[num2].In(_mod.Texts));
				}
				else
				{
					Plugin.Error("ui-settings-choice-value-out-of-range", Owner + ": " + settingsChoice.Title.In(_mod.Texts) + " has the value " + num2 + ", which is none of its " + settingsChoice.Options.Count + " options; it shows no option.");
					NativeUi.SetText(row.Value, "");
				}
			}
			bool flag2 = settingsChoice.Enabled?.Invoke() ?? true;
			if (all || flag2 != row.ShownEnabled)
			{
				row.ShownEnabled = flag2;
				row.Choice.SetEnabled(flag2);
			}
		}
		ShowHint(row, all);
	}

	private void ShowHint(Row row, bool all)
	{
		SettingsRow source = row.Source;
		string text = ((source is SettingsChoice settingsChoice) ? settingsChoice.Hint : ((!(source is SettingsToggle settingsToggle)) ? null : settingsToggle.Hint))?.Invoke()?.In(_mod.Texts);
		if (text == "")
		{
			text = null;
		}
		if (all || !(text == row.Hint))
		{
			row.Hint = text;
			row.Tip = ((text == null) ? null : new TooltipInfo(NativeObjects.Zeroed<TooltipInfo>())
			{
				UseTooptip = true,
				PositionType = TooltipPositionType.UnderElement,
				TooltipText = text
			});
			row.Item.TooltipInfo = row.Tip ?? new TooltipInfo(NativeObjects.Zeroed<TooltipInfo>());
		}
	}

	private static void Run(Row row, Action<Row> action)
	{
		try
		{
			action(row);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-settings-row-failed", row.Group.Owner + " failed: " + ex);
		}
	}

	private static bool ShowOwn(IntPtr control)
	{
		if (!ByControl.TryGetValue(control, out Row value))
		{
			return true;
		}
		Run(value, delegate(Row r)
		{
			r.Group.Show(r, all: true);
		});
		return false;
	}
}
