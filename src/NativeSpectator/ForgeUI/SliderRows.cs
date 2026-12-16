using System;
using System.Collections.Generic;
using System.Reflection;
using CellMenu;
using ForgeCore;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

internal sealed class SliderRows : PageRows
{
	private sealed class Row
	{
		internal SliderRows Group;

		internal CM_SettingsItem Item;

		internal CM_SettingScrollReceiver? Slider;

		internal SettingsSlider? Source;
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_SettingScrollReceiver), "DoScrollDelta")]
	private static class SliderScroll
	{
		[HarmonyPrefix]
		private static bool Prefix(CM_SettingScrollReceiver __instance, float delta)
		{
			if (!BySlider.TryGetValue(__instance.Pointer, out Row value))
			{
				return true;
			}
			try
			{
				value.Group.Scroll(value, delta);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-slider-failed", "A slider of " + value.Group.Id + " failed: " + ex);
			}
			return false;
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch]
	private static class SliderSkip
	{
		private static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(CM_SettingScrollReceiver), "UpdateText");
			yield return AccessTools.Method(typeof(CM_SettingScrollReceiver), "ResetValue");
		}

		[HarmonyPrefix]
		private static bool Prefix(CM_SettingScrollReceiver __instance)
		{
			return !BySlider.ContainsKey(__instance.Pointer);
		}
	}

	private const float RefreshInterval = 0.5f;

	private static readonly System.Collections.Generic.Dictionary<IntPtr, Row> BySlider = new System.Collections.Generic.Dictionary<IntPtr, Row>();

	private readonly eSettingsSubMenuId _page;

	private readonly eCellSettingID _template;

	private readonly string _headingKey;

	private readonly System.Collections.Generic.IReadOnlyList<SettingsSlider> _sliders;

	private readonly Action? _onPageReset;

	private readonly System.Collections.Generic.List<Row> _rows = new System.Collections.Generic.List<Row>();

	private CM_ScrollWindow? _window;

	private int _titlesVersion = -1;

	private float _nextRefresh;

	private float _draggedAt = -10f;

	internal string Id { get; }

	internal override PageBuilder Builder => PageBuilder.Submenu;

	internal override eSettingsSubMenuId Page => _page;

	internal override string Owner => "the sliders of " + Id;

	internal SliderRows(string id, eSettingsSubMenuId page, eCellSettingID template, string headingKey, System.Collections.Generic.IReadOnlyList<SettingsSlider> sliders, Action? onPageReset)
	{
		Id = id;
		_page = page;
		_template = template;
		_headingKey = headingKey;
		_sliders = sliders;
		_onPageReset = onPageReset;
	}

	internal override void Update()
	{
		if (_window == null || _window.WasCollected || _rows.Count == 0)
		{
			return;
		}
		float unscaledTime = Frame.UnscaledTime;
		if (unscaledTime < _nextRefresh)
		{
			return;
		}
		_nextRefresh = unscaledTime + 0.5f;
		if (!_window.gameObject.activeInHierarchy)
		{
			return;
		}
		try
		{
			if (_titlesVersion != UITexts.Version)
			{
				Titles();
			}
			if (!(unscaledTime - _draggedAt > 0.5f))
			{
				return;
			}
			foreach (Row row in _rows)
			{
				Show(row);
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-slider-rows-failed-update", "The slider rows of " + Id + " failed to update: " + ex);
		}
	}

	internal override void Append(CM_ScrollWindow window, Il2CppSystem.Collections.Generic.List<iScrollWindowContent> content)
	{
		Release();
		CM_SettingsItem template = null;
		for (int i = 0; i < content.Count; i++)
		{
			CM_SettingsItem cM_SettingsItem = content[i]?.TryCast<CM_SettingsItem>();
			CM_SettingScrollReceiver cM_SettingScrollReceiver = ((cM_SettingsItem == null) ? null : cM_SettingsItem.GetComponentInChildren<CM_SettingScrollReceiver>(includeInactive: true));
			if (!(cM_SettingsItem == null) && !(cM_SettingScrollReceiver == null) && cM_SettingScrollReceiver.m_settingId == _template && !(cM_SettingScrollReceiver.m_handle == null))
			{
				template = cM_SettingsItem;
				break;
			}
		}
		if (template == null)
		{
			Plugin.Error("ui-games-settings-page-has-no-slider", "The game's " + _page.ToString() + " settings page has no " + _template.ToString() + " slider row to add " + Owner + " to.");
			return;
		}
		_window = window;
		SettingsPages.CopyRows(this, template, "ForgeUI.SliderRows." + Id, content, delegate(Transform holder)
		{
			_rows.Add(Copy(template, holder, null));
			foreach (SettingsSlider slider in _sliders)
			{
				_rows.Add(Copy(template, holder, slider));
			}
			return _rows.ConvertAll((Row row) => row.Item);
		});
		Titles();
		foreach (Row row in _rows)
		{
			Show(row);
		}
	}

	internal override void PageReset()
	{
		_onPageReset?.Invoke();
		foreach (Row row in _rows)
		{
			Show(row);
		}
	}

	private Row Copy(CM_SettingsItem template, Transform holder, SettingsSlider? source)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(template.gameObject, holder);
		gameObject.name = "ForgeUI.Slider." + Id + "." + (source?.Id ?? "heading");
		NativeUi.StripLocalization(gameObject);
		CM_SettingsItem component = gameObject.GetComponent<CM_SettingsItem>();
		CM_SettingScrollReceiver componentInChildren = gameObject.GetComponentInChildren<CM_SettingScrollReceiver>(includeInactive: true);
		Row row = new Row
		{
			Group = this,
			Item = component,
			Slider = ((source == null) ? null : componentInChildren),
			Source = source
		};
		SettingsPages.Copies.Add(component.Pointer);
		if (componentInChildren != null)
		{
			BySlider[componentInChildren.Pointer] = row;
			if (componentInChildren.m_handle != null)
			{
				componentInChildren.m_handle.ID = CM_PageBase.NextCellItemID();
			}
		}
		if (source == null)
		{
			if (component.m_inputAlign != null)
			{
				component.m_inputAlign.gameObject.SetActive(value: false);
			}
			else if (componentInChildren != null)
			{
				componentInChildren.gameObject.SetActive(value: false);
			}
		}
		return row;
	}

	private void Release()
	{
		foreach (Row row in _rows)
		{
			if (row.Slider != null && !row.Slider.WasCollected)
			{
				BySlider.Remove(row.Slider.Pointer);
			}
		}
		SettingsPages.Drop(_window, _rows.ConvertAll((Row row) => row.Item));
		_rows.Clear();
		_window = null;
	}

	private static void Show(Row row)
	{
		CM_SettingScrollReceiver slider = row.Slider;
		if (slider == null || slider.WasCollected || row.Source == null)
		{
			return;
		}
		float value = row.Source.Get();
		Vector2 handleLocalXPosMinMax = slider.m_handleLocalXPosMinMax;
		if (slider.m_handle != null && !slider.m_handle.WasCollected)
		{
			Transform transform = slider.m_handle.transform;
			Vector3 localPosition = transform.localPosition;
			float num = SliderMath.PositionOf(value, handleLocalXPosMinMax.x, handleLocalXPosMinMax.y);
			if (Math.Abs(localPosition.x - num) > 0.0001f)
			{
				localPosition.x = num;
				transform.localPosition = localPosition;
			}
		}
		if (slider.m_progress != null)
		{
			NativeUi.SetText(slider.m_progress, SliderMath.Text(value));
		}
	}

	private void Titles()
	{
		_titlesVersion = UITexts.Version;
		UITexts texts = UIKit.Kit.Texts;
		foreach (Row row in _rows)
		{
			if (row.Item != null && !row.Item.WasCollected && row.Item.m_title != null)
			{
				NativeUi.SetText(row.Item.m_title, texts.Text((row.Source == null) ? _headingKey : row.Source.TextKey));
			}
		}
	}

	private void Scroll(Row row, float delta)
	{
		CM_SettingScrollReceiver slider = row.Slider;
		if (!(row.Source == null) && !(slider.m_handle == null))
		{
			Vector2 handleLocalXPosMinMax = slider.m_handleLocalXPosMinMax;
			Transform transform = slider.m_handle.transform;
			Vector3 localPosition = transform.localPosition;
			localPosition.x = SliderMath.Step(localPosition.x, delta, handleLocalXPosMinMax.x, handleLocalXPosMinMax.y);
			transform.localPosition = localPosition;
			float num = SliderMath.ValueAt(localPosition.x, handleLocalXPosMinMax.x, handleLocalXPosMinMax.y);
			row.Source.Set(num);
			if (slider.m_progress != null)
			{
				NativeUi.SetText(slider.m_progress, SliderMath.Text(num));
			}
			_draggedAt = Frame.UnscaledTime;
		}
	}
}
