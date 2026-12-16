using System;
using BoosterImplants;
using CellMenu;
using GameData;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeUI;

public sealed class GameBoosters
{
	[PatchGroup(PatchGroup.Boosters)]
	[HarmonyPatch(typeof(PUI_BoosterIconActiveDisplay), "UpdateBoosterIconsActiveState")]
	private static class Updated
	{
		private static void Postfix(PUI_BoosterIconActiveDisplay __instance)
		{
			try
			{
				UIKit.Boosters.Read(__instance);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-reading-boosters-failed", "Reading the boosters failed: " + ex);
			}
		}
	}

	private const int Max = 8;

	private readonly Sprite?[] _icons = new Sprite[8];

	private readonly string[] _names = new string[8];

	public int Version { get; private set; }

	public int Count { get; private set; }

	public event Action? Changed;

	internal GameBoosters()
	{
		for (int i = 0; i < 8; i++)
		{
			_names[i] = "";
		}
	}

	public Sprite? Icon(int index)
	{
		if ((uint)index >= (uint)Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return _icons[index];
	}

	public string Name(int index)
	{
		if ((uint)index >= (uint)Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return _names[index];
	}

	private void Read(PUI_BoosterIconActiveDisplay display)
	{
		Il2CppReferenceArray<CM_BoosterIcon> boosterIcons = display.m_boosterIcons;
		Il2CppReferenceArray<BoosterImplantInstance> boosterImplantInstances = display.m_boosterImplantInstances;
		int num = 0;
		bool flag = false;
		if (boosterIcons != null && boosterImplantInstances != null)
		{
			for (int i = 0; i < boosterIcons.Length && i < boosterImplantInstances.Length; i++)
			{
				if (num >= 8)
				{
					break;
				}
				BoosterImplantInstance boosterImplantInstance = boosterImplantInstances[i];
				if (boosterImplantInstance != null)
				{
					Sprite sprite = boosterIcons[i]?.m_iconForegroundRenderer?.Sprite?.sprite;
					string text = NameOf(boosterImplantInstance.BoosterImplantID, _names[num]);
					if (_icons[num] != sprite || _names[num] != text)
					{
						flag = true;
					}
					_icons[num] = sprite;
					_names[num] = text;
					num++;
				}
			}
		}
		if (num != Count)
		{
			flag = true;
		}
		for (int j = num; j < Count; j++)
		{
			_icons[j] = null;
			_names[j] = "";
		}
		Count = num;
		if (!flag)
		{
			return;
		}
		Version++;
		try
		{
			this.Changed?.Invoke();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-boosters-listener-failed", "A boosters listener failed: " + ex);
		}
	}

	private static string NameOf(uint id, string known)
	{
		try
		{
			return BoosterImplantTemplateDataBlock.GetPublicName(id) ?? "";
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-booster-name-could-not-be-read", "A booster name could not be read, so the name already known is kept: " + ex);
			return known;
		}
	}
}
