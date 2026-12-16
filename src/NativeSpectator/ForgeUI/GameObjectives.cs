using System;
using ForgeCore;
using GameData;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem;
using LevelGeneration;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class GameObjectives
{
	[PatchGroup(PatchGroup.Objectives)]
	[HarmonyPatch(typeof(PUI_ObjectiveTimer), "SetTimerActive")]
	private static class TimerActiveChanged
	{
		private static void Postfix(bool value)
		{
			GameObjectives objectives = UIKit.Objectives;
			objectives._timerSecond = int.MinValue;
			objectives.SetTimer(value, objectives.TimerTitle, value ? objectives.TimerText : "");
		}
	}

	[PatchGroup(PatchGroup.Objectives)]
	[HarmonyPatch(typeof(PUI_ObjectiveTimer), "UpdateTimerTitle")]
	private static class TimerTitleChanged
	{
		private static void Postfix(string timerTitle)
		{
			GameObjectives objectives = UIKit.Objectives;
			objectives.SetTimer(objectives.TimerActive, timerTitle ?? "", objectives.TimerText);
		}
	}

	[PatchGroup(PatchGroup.Objectives)]
	[HarmonyPatch(typeof(PUI_ObjectiveTimer), "UpdateTimerText")]
	private static class TimerTextChanged
	{
		private static void Postfix(PUI_ObjectiveTimer __instance, float timer)
		{
			GameObjectives objectives = UIKit.Objectives;
			int num = (int)System.Math.Floor(timer);
			if (num != objectives._timerSecond)
			{
				objectives._timerSecond = num;
				TextMeshPro timerText = __instance.m_timerText;
				objectives.SetTimer(objectives.TimerActive, objectives.TimerTitle, (timerText != null && !timerText.WasCollected) ? (timerText.text ?? "") : "");
			}
		}
	}

	[PatchGroup(PatchGroup.Objectives)]
	[HarmonyPatch(typeof(PlayerGuiLayer), "UpdateObjectives")]
	private static class LayersPatch
	{
		private static void Postfix(LG_LayerType layer, Il2CppSystem.Func<string> mainObjective, WardenObjectiveDataBlock data, eWardenSubObjectiveStatus sub, bool visible)
		{
			GameObjectives objectives = UIKit.Objectives;
			if (layer < (LG_LayerType)3)
			{
				objectives._main[(uint)layer] = mainObjective;
				objectives._data[(uint)layer] = data;
				objectives._step[(uint)layer] = sub;
				objectives._visible[(uint)layer] = visible;
				objectives._dirty = true;
			}
		}
	}

	[PatchGroup(PatchGroup.Objectives)]
	[HarmonyPatch(typeof(PlayerGuiLayer), "UpdateObjectiveHeader")]
	private static class HeaderPatch
	{
		private static void Postfix(Il2CppSystem.Func<string> header)
		{
			UIKit.Objectives._header = header;
			UIKit.Objectives._dirty = true;
		}
	}

	private const int Lines = 8;

	private const float Every = 0.5f;

	private readonly Il2CppSystem.Func<string>?[] _main = new Il2CppSystem.Func<string>[3];

	private readonly WardenObjectiveDataBlock?[] _data = new WardenObjectiveDataBlock[3];

	private readonly eWardenSubObjectiveStatus[] _step = new eWardenSubObjectiveStatus[3];

	private readonly bool[] _visible = new bool[3];

	private readonly ObjectiveLayer[] _layers = new ObjectiveLayer[3];

	private readonly int[] _progressionId = new int[8];

	private readonly Il2CppSystem.Func<string>?[] _progressionHeader = new Il2CppSystem.Func<string>[8];

	private readonly Il2CppSystem.Func<string>?[] _progressionText = new Il2CppSystem.Func<string>[8];

	private readonly ObjectiveLine[] _progression = new ObjectiveLine[8];

	private Il2CppSystem.Func<string>? _header;

	private string _headerText = "";

	private int _layerCount;

	private int _progressionCount;

	private float _next;

	private bool _dirty;

	private int _timerSecond = int.MinValue;

	private string _mapPrompt = "";

	public int Version { get; private set; }

	public string Header
	{
		get
		{
			Tick();
			return _headerText;
		}
	}

	public int MapViewers { get; private set; } = -1;

	public string MapPrompt { get; private set; } = "";

	public bool TimerActive { get; private set; }

	public string TimerTitle { get; private set; } = "";

	public string TimerText { get; private set; } = "";

	public int Count
	{
		get
		{
			Tick();
			return _layerCount;
		}
	}

	public int ProgressionCount
	{
		get
		{
			Tick();
			return _progressionCount;
		}
	}

	public event System.Action? Changed;

	internal void ReadInFull()
	{
		_dirty = true;
	}

	internal GameObjectives()
	{
		for (int i = 0; i < 3; i++)
		{
			_layers[i] = new ObjectiveLayer((ObjectiveTier)i, "", "", "", ObjectiveStatus.FindLocationInfo, visible: false);
		}
		GameEvents.LanguageChanged += ForgetTags;
	}

	private void ForgetTags()
	{
		for (int i = 0; i < 3; i++)
		{
			ObjectiveLayer objectiveLayer = _layers[i];
			_layers[i] = new ObjectiveLayer(objectiveLayer.Tier, "", objectiveLayer.Main, objectiveLayer.Sub, objectiveLayer.Status, objectiveLayer.Visible);
		}
		_dirty = true;
	}

	private void SetTimer(bool active, string title, string text)
	{
		if (TimerActive == active && TimerTitle == title && TimerText == text)
		{
			return;
		}
		TimerActive = active;
		TimerTitle = title;
		TimerText = text;
		Version++;
		try
		{
			this.Changed?.Invoke();
		}
		catch (System.Exception ex)
		{
			Plugin.Error("ui-objectives-listener-failed", "An objectives listener failed: " + ex);
		}
	}

	public ObjectiveLayer Layer(int index)
	{
		Tick();
		if ((uint)index >= (uint)_layerCount)
		{
			throw new System.ArgumentOutOfRangeException("index");
		}
		int num = -1;
		for (int i = 0; i < 3; i++)
		{
			if (_layers[i].Visible && ++num == index)
			{
				return _layers[i];
			}
		}
		return default(ObjectiveLayer);
	}

	public ObjectiveLine Progression(int index)
	{
		Tick();
		if ((uint)index >= (uint)_progressionCount)
		{
			throw new System.ArgumentOutOfRangeException("index");
		}
		return _progression[index];
	}

	internal void Tick()
	{
		float unscaledTime = Frame.UnscaledTime;
		if (!_dirty && unscaledTime < _next)
		{
			return;
		}
		_dirty = false;
		_next = unscaledTime + 0.5f;
		bool flag = false;
		try
		{
			flag |= Set(ref _headerText, Call(_header));
			PUI_GameObjectives pUI_GameObjectives = GuiManager.PlayerLayer?.m_wardenObjective;
			int num = CountViewers(pUI_GameObjectives);
			if (num != MapViewers)
			{
				MapViewers = num;
				flag = true;
			}
			TextMeshPro textMeshPro = pUI_GameObjectives?.m_pressBtn_Text;
			if (Set(ref _mapPrompt, (textMeshPro != null && !textMeshPro.WasCollected) ? (textMeshPro.text ?? "") : ""))
			{
				MapPrompt = _mapPrompt;
				flag = true;
			}
			int num2 = 0;
			for (int i = 0; i < 3; i++)
			{
				ObjectiveLayer objectiveLayer = _layers[i];
				bool flag2 = _visible[i] && _main[i] != null;
				string text = (flag2 ? Call(_main[i]) : "");
				string text2 = ((flag2 && pUI_GameObjectives != null && _data[i] != null) ? Safe(pUI_GameObjectives.GetSubObjectiveText(LayerType(i), _data[i], _step[i], showPrevious: false)) : "");
				string text3 = ((objectiveLayer.Tag.Length > 0 || pUI_GameObjectives == null) ? objectiveLayer.Tag : Safe(PUI_GameObjectives.GetGameObjectiveTagFromLayer_Localized(LayerType(i))));
				ObjectiveStatus objectiveStatus = (ObjectiveStatus)_step[i];
				if (objectiveLayer.Visible != flag2 || objectiveLayer.Main != text || objectiveLayer.Sub != text2 || objectiveLayer.Tag != text3 || objectiveLayer.Status != objectiveStatus)
				{
					_layers[i] = new ObjectiveLayer((ObjectiveTier)i, text3, text, text2, objectiveStatus, flag2);
					flag = true;
				}
				if (flag2)
				{
					num2++;
				}
			}
			flag |= num2 != _layerCount;
			_layerCount = num2;
			for (int j = 0; j < _progressionCount; j++)
			{
				string text4 = Call(_progressionHeader[j]);
				string text5 = Call(_progressionText[j]);
				if (!(text4 == _progression[j].Header) || !(text5 == _progression[j].Text))
				{
					_progression[j] = new ObjectiveLine(text4, text5);
					flag = true;
				}
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Error("ui-reading-objectives-failed", "Reading the objectives failed: " + ex);
		}
		if (!flag)
		{
			return;
		}
		Version++;
		try
		{
			this.Changed?.Invoke();
		}
		catch (System.Exception ex2)
		{
			Plugin.Error("ui-objectives-listener-failed", "An objectives listener failed: " + ex2);
		}
	}

	private static int CountViewers(PUI_GameObjectives? objectives)
	{
		Il2CppReferenceArray<SpriteRenderer> il2CppReferenceArray = objectives?.m_playersActiveInMapIcons;
		if (il2CppReferenceArray == null)
		{
			return -1;
		}
		int num = 0;
		for (int i = 0; i < il2CppReferenceArray.Length; i++)
		{
			SpriteRenderer spriteRenderer = il2CppReferenceArray[i];
			if (spriteRenderer != null && !spriteRenderer.WasCollected && spriteRenderer.enabled && spriteRenderer.gameObject.activeSelf)
			{
				num++;
			}
		}
		return num;
	}

	private static LG_LayerType LayerType(int i)
	{
		return (LG_LayerType)i;
	}

	private static bool Set(ref string field, string value)
	{
		if (field == value)
		{
			return false;
		}
		field = value;
		return true;
	}

	private static string Call(Il2CppSystem.Func<string>? text)
	{
		if (text == null)
		{
			return "";
		}
		try
		{
			return text.Invoke() ?? "";
		}
		catch (System.Exception ex)
		{
			Plugin.Error("ui-game-text-readout", "A game text readout could not be read: " + ex);
			return "";
		}
	}

	private static string Safe(string? text)
	{
		return text ?? "";
	}

	internal void Clear()
	{
		for (int i = 0; i < 3; i++)
		{
			_main[i] = null;
			_data[i] = null;
			_visible[i] = false;
		}
		_header = null;
		_progressionCount = 0;
		ForgetTags();
		_timerSecond = int.MinValue;
		SetTimer(active: false, "", "");
	}

	internal static void Subscribe()
	{
		GameHooks.ProgressionObjectiveSet.After(delegate((PUI_GameObjectives Panel, int Id, Il2CppSystem.Func<string> Header, Il2CppSystem.Func<string> Text) call, bool _)
		{
			SetProgression(call.Id, call.Header, call.Text);
		});
		GameHooks.ProgressionObjectiveRemoved.After(delegate((PUI_GameObjectives Panel, int Id) call, bool _)
		{
			RemoveProgression(call.Id);
		});
		GameHooks.ObjectivesCleaned.After(delegate
		{
			UIKit.Objectives.Clear();
		});
	}

	private static void SetProgression(int ID, Il2CppSystem.Func<string> getHeaderText, Il2CppSystem.Func<string> getSubObjtext)
	{
		GameObjectives objectives = UIKit.Objectives;
		int num = -1;
		for (int i = 0; i < objectives._progressionCount; i++)
		{
			if (objectives._progressionId[i] == ID)
			{
				num = i;
				break;
			}
		}
		if (num < 0)
		{
			if (objectives._progressionCount >= 8)
			{
				return;
			}
			num = objectives._progressionCount++;
			objectives._progression[num] = new ObjectiveLine("", "");
		}
		objectives._progressionId[num] = ID;
		objectives._progressionHeader[num] = getHeaderText;
		objectives._progressionText[num] = getSubObjtext;
		objectives._dirty = true;
	}

	private static void RemoveProgression(int ID)
	{
		GameObjectives objectives = UIKit.Objectives;
		for (int i = 0; i < objectives._progressionCount; i++)
		{
			if (objectives._progressionId[i] == ID)
			{
				for (int j = i; j < objectives._progressionCount - 1; j++)
				{
					objectives._progressionId[j] = objectives._progressionId[j + 1];
					objectives._progressionHeader[j] = objectives._progressionHeader[j + 1];
					objectives._progressionText[j] = objectives._progressionText[j + 1];
					objectives._progression[j] = objectives._progression[j + 1];
				}
				objectives._progressionCount--;
				objectives.Version++;
				objectives._dirty = true;
				break;
			}
		}
	}
}
