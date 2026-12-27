using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HawReplayFoundation;
using LevelGeneration;
using UnityEngine;

namespace ForgeReplay;

internal static class SpectatorResources
{
	internal readonly record struct ResourceLabel(Vector3 At, string Label, Color Colour);

	private readonly record struct Style(string Name, int UnitsPerUse, Color Colour);

	private static readonly Dictionary<uint, Style> Styles = new Dictionary<uint, Style>();

	private static readonly List<ResourceLabel> Labels = new List<ResourceLabel>();

	private static float _scanAfter;

	private static bool _warned;

	internal static List<ResourceLabel> Near(Vector3 eye)
	{
		if (Frame.UnscaledTime < _scanAfter)
		{
			return Labels;
		}
		_scanAfter = Frame.UnscaledTime + 0.5f;
		Labels.Clear();
		try
		{
			if (Styles.Count == 0)
			{
				ReadResourceHelper();
			}
			if (Styles.Count == 0)
			{
				return Labels;
			}
			foreach (LG_PickupItem_Sync item in UnityEngine.Object.FindObjectsOfType<LG_PickupItem_Sync>())
			{
				if (item == null || !item.gameObject.activeInHierarchy || item.item?.ItemDataBlock == null || !Styles.TryGetValue(item.item.ItemDataBlock.persistentID, out var value))
				{
					continue;
				}
				Vector3 position = item.transform.position;
				if (!((position - eye).sqrMagnitude > 1225f))
				{
					pPickupItemState currentState = item.GetCurrentState();
					if (currentState.status == ePickupItemStatus.PlacedInLevel)
					{
						int num = ((value.UnitsPerUse > 0) ? Mathf.FloorToInt(currentState.custom.ammo / (float)value.UnitsPerUse) : 0);
						Labels.Add(new ResourceLabel(position, (num > 0) ? $"{value.Name} ×{num}" : value.Name, value.Colour));
					}
				}
			}
			Labels.Sort((ResourceLabel a, ResourceLabel b) => (a.At - eye).sqrMagnitude.CompareTo((b.At - eye).sqrMagnitude));
			if (Labels.Count > 28)
			{
				Labels.RemoveRange(28, Labels.Count - 28);
			}
		}
		catch (Exception ex)
		{
			if (!_warned)
			{
				Plugin.Logger.Error("Localia resource labels: " + ex.Message);
			}
			_warned = true;
		}
		return Labels;
	}

	private static void ReadResourceHelper()
	{
		if (!IL2CPPChainloader.Instance.Plugins.TryGetValue("Localia.ResourceHelper", out var value) || value.Instance == null || !(value.Instance.GetType().Assembly.GetType("ResourceHelper.Res_Manager")?.GetField("RES_BNK", BindingFlags.Static | BindingFlags.Public)?.GetValue(null) is IDictionary dictionary))
		{
			return;
		}
		foreach (DictionaryEntry item in dictionary)
		{
			if (item.Key is uint key && item.Value != null)
			{
				Type type = item.Value.GetType();
				string text = (type.GetProperty("config_name")?.GetValue(item.Value) as ConfigEntry<string>)?.Value ?? (type.GetField("default_name")?.GetValue(item.Value) as string);
				if (!string.IsNullOrWhiteSpace(text))
				{
					int unitsPerUse = ((type.GetField("ammoType")?.GetValue(item.Value) is int num) ? num : 0);
					Color colour = ((type.GetField("color")?.GetValue(item.Value) is Color color) ? color : Color.white);
					Styles[key] = new Style(text, unitsPerUse, colour);
				}
			}
		}
	}

	internal static void Clear()
	{
		Styles.Clear();
		Labels.Clear();
		_scanAfter = 0f;
		_warned = false;
	}
}
