using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using Player;
using SNetwork;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class TeammateOverheads
{
	private sealed class Line
	{
		internal TextMeshPro? Text;

		internal IntPtr Anchor;

		internal string Shown = "";

		internal Color Colour;
	}

	[PatchGroup(PatchGroup.Markers)]
	[HarmonyPatch(typeof(PlaceNavMarkerOnGO), "UpdateExtraInfo")]
	private static class RefreshPatch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(PlaceNavMarkerOnGO __instance)
		{
			if (TeammateTags.OverheadCount == 0 || __instance == null)
			{
				return;
			}
			try
			{
				Refresh(__instance);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-drawing-teammate-overhead-line-failed", "Drawing a teammate overhead line failed: " + ex);
			}
		}
	}

	[PatchGroup(PatchGroup.Markers)]
	[HarmonyPatch(typeof(PlaceNavMarkerOnGO), "OnDestroy")]
	private static class DestroyPatch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(PlaceNavMarkerOnGO __instance)
		{
			if (__instance == null || Lines.Count == 0)
			{
				return;
			}
			try
			{
				if (Lines.Remove(__instance.Pointer, out Line value))
				{
					Release(value);
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-freeing-teammate-overhead-line-failed", "Freeing a teammate overhead line failed: " + ex);
			}
		}
	}

	private static readonly Dictionary<IntPtr, Line> Lines = new Dictionary<IntPtr, Line>();

	private static readonly StringBuilder Join = new StringBuilder();

	internal static void Clear()
	{
		foreach (Line value in Lines.Values)
		{
			Release(value);
		}
		Lines.Clear();
	}

	private static void Refresh(PlaceNavMarkerOnGO marker)
	{
		PlayerAgent player = marker.Player;
		TextMeshPro textMeshPro = marker.m_marker?.m_playerName;
		SNet_Player sNet_Player = ((player == null || player.IsLocallyOwned) ? null : player.Owner);
		IntPtr pointer = marker.Pointer;
		Lines.TryGetValue(pointer, out Line value);
		if (textMeshPro == null || sNet_Player == null || sNet_Player.Pointer == IntPtr.Zero)
		{
			Drop(pointer, value);
			return;
		}
		Join.Clear();
		Color? color = null;
		foreach (TeammateTagSource item in TeammateTags.All)
		{
			if (item.Place == TeammateTagPlace.Overhead && item.Read(sNet_Player, out var tag) && !string.IsNullOrEmpty(tag.Text))
			{
				if (Join.Length > 0)
				{
					Join.Append('\n');
				}
				Join.Append(tag.Text);
				Color valueOrDefault = color.GetValueOrDefault();
				if (!color.HasValue)
				{
					valueOrDefault = tag.Colour ?? item.Colour;
					color = valueOrDefault;
				}
			}
		}
		if (Join.Length == 0)
		{
			Drop(pointer, value);
			return;
		}
		if (!textMeshPro.gameObject.activeInHierarchy)
		{
			if (value?.Text != null)
			{
				value.Text.gameObject.SetActive(value: false);
			}
			return;
		}
		if (value == null)
		{
			value = (Lines[pointer] = new Line());
		}
		if (value.Text != null && value.Anchor != textMeshPro.Pointer)
		{
			Release(value);
		}
		if (value.Text == null)
		{
			value.Text = Create(textMeshPro);
			value.Shown = "";
			value.Colour = value.Text.color;
		}
		TextMeshPro text = value.Text;
		value.Anchor = textMeshPro.Pointer;
		if (!Join.Equals(value.Shown.AsSpan()))
		{
			text.SetText(value.Shown = Join.ToString());
		}
		if (!text.gameObject.activeSelf)
		{
			text.gameObject.SetActive(value: true);
		}
		if (value.Colour != color.Value)
		{
			text.color = (value.Colour = color.Value);
		}
		Bounds textBounds = textMeshPro.textBounds;
		Vector3 vector = new Vector3(textBounds.center.x, 2f * textBounds.center.y - textBounds.min.y + 4f, 0f);
		if (text.transform.localPosition != vector)
		{
			text.transform.localPosition = vector;
		}
	}

	private static void Drop(IntPtr key, Line? line)
	{
		if (line != null)
		{
			Release(line);
			Lines.Remove(key);
		}
	}

	private static void Release(Line line)
	{
		if (line.Text != null)
		{
			UnityEngine.Object.Destroy(line.Text.gameObject);
		}
		line.Text = null;
		line.Anchor = IntPtr.Zero;
	}

	private static TextMeshPro Create(TextMeshPro source)
	{
		GameObject gameObject = new GameObject("ForgeUI.TeammateOverhead");
		try
		{
			gameObject.layer = source.gameObject.layer;
			gameObject.transform.SetParent(source.transform, worldPositionStays: false);
			TextMeshPro textMeshPro = gameObject.AddComponent<TextMeshPro>();
			textMeshPro.font = source.font;
			textMeshPro.fontSharedMaterial = source.fontSharedMaterial;
			textMeshPro.fontSize = source.fontSize;
			textMeshPro.rectTransform.sizeDelta = source.rectTransform.sizeDelta;
			textMeshPro.color = source.color;
			textMeshPro.transform.localRotation = Quaternion.identity;
			textMeshPro.transform.localScale = Vector3.one;
			textMeshPro.margin = Vector4.zero;
			textMeshPro.enableAutoSizing = false;
			textMeshPro.richText = true;
			textMeshPro.overrideColorTags = false;
			textMeshPro.enableVertexGradient = false;
			textMeshPro.alignment = TextAlignmentOptions.Top;
			textMeshPro.overflowMode = TextOverflowModes.Overflow;
			textMeshPro.SetText("");
			RectTransform rectTransform = textMeshPro.rectTransform;
			Vector2 anchorMin = (rectTransform.anchorMax = source.rectTransform.pivot);
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0.5f, 0f);
			return textMeshPro;
		}
		catch
		{
			UnityEngine.Object.Destroy(gameObject);
			throw;
		}
	}
}
