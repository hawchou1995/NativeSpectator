using System;
using System.Collections.Generic;
using CellMenu;
using ForgeCore;
using SNetwork;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class LobbyStrips
{
	private sealed class Row
	{
		internal MenuCanvas Canvas;

		internal Sprite?[] Icons;

		internal string?[] Texts;

		internal bool[] Free;

		internal int Count = -1;

		internal float Left;

		internal float Width;

		internal float Height;

		internal float Squash = 1f;

		internal bool Dirty;

		internal bool Reported;
	}

	private const float Cut = 12f;

	private const float PadX = 10f;

	private const float PadY = 7f;

	private const float TextShare = 0.3f;

	private static readonly Color Fill = new Color(0.14f, 0.16f, 0.18f, 0.88f);

	private static readonly Color Line = new Color(0.92f, 0.94f, 0.96f, 0.85f);

	private static readonly Color Band = new Color(0.92f, 0.94f, 0.96f, 0.45f);

	private static readonly Color FreeLine = new Color(0.92f, 0.94f, 0.96f, 0.28f);

	private static readonly Registry<LobbyStrip> Registered = new Registry<LobbyStrip>();

	private static readonly Dictionary<IntPtr, Dictionary<string, Row>> Rows = new Dictionary<IntPtr, Dictionary<string, Row>>();

	internal static bool Any => Registered.Ordered.Count != 0;

	internal static bool Add(LobbyStrip strip)
	{
		string text = Registered.Add(strip.Id, strip);
		if (text == null)
		{
			return true;
		}
		Plugin.Error("ui-lobby-strip-not-added", "Lobby strip not added: " + text + ".");
		return false;
	}

	internal static void Remove(LobbyStrip strip)
	{
		if (!Registered.Remove(strip.Id, strip))
		{
			return;
		}
		foreach (Dictionary<string, Row> value2 in Rows.Values)
		{
			if (value2.Remove(strip.Id, out var value))
			{
				value.Canvas.Destroy();
			}
		}
	}

	internal static void Forget(IntPtr bar)
	{
		if (!Rows.Remove(bar, out Dictionary<string, Row> value))
		{
			return;
		}
		foreach (Row value2 in value.Values)
		{
			value2.Canvas.Destroy();
		}
	}

	internal static int Collect(CM_PlayerLobbyBar bar, CM_LobbyScrollItem clothes, bool measured, HudBox box)
	{
		if (!Any)
		{
			return 0;
		}
		if (!Rows.TryGetValue(bar.Pointer, out Dictionary<string, Row> value))
		{
			value = (Rows[bar.Pointer] = new Dictionary<string, Row>());
		}
		SNet_Player player = bar.m_player;
		int num = 0;
		IReadOnlyList<LobbyStrip> ordered = Registered.Ordered;
		for (int i = 0; i < ordered.Count; i++)
		{
			LobbyStrip lobbyStrip = ordered[i];
			IReadOnlyList<LobbyStripItem> readOnlyList = null;
			if (measured && player != null)
			{
				try
				{
					readOnlyList = lobbyStrip.Items(player);
				}
				catch (Exception ex)
				{
					Plugin.Error("ui-lobby-strip-items-failed", "Lobby strip '" + lobbyStrip.Id + "' items failed: " + ex);
				}
			}
			if (!Registered.Contains(lobbyStrip.Id, lobbyStrip))
			{
				continue;
			}
			int num2 = ((readOnlyList != null) ? Math.Min(readOnlyList.Count, lobbyStrip.Max) : 0);
			value.TryGetValue(lobbyStrip.Id, out var value2);
			if (num2 == 0)
			{
				if (value2 != null)
				{
					value2.Count = 0;
					if (value2.Canvas.Alive && value2.Canvas.Root.activeSelf)
					{
						value2.Canvas.Root.SetActive(value: false);
					}
				}
				continue;
			}
			if (value2 == null || !value2.Canvas.Alive)
			{
				Row row = Create(clothes, lobbyStrip);
				if (row == null)
				{
					continue;
				}
				value2 = (value[lobbyStrip.Id] = row);
			}
			value2.Dirty |= Changed(value2, lobbyStrip, readOnlyList, num2, box.Left, box.Width, box.Height);
			num++;
		}
		return num;
	}

	internal static void Place(IntPtr bar, Vector3 origin, float centre, LobbySpots spots, int index, float room)
	{
		Dictionary<string, Row> dictionary = Rows[bar];
		IReadOnlyList<LobbyStrip> ordered = Registered.Ordered;
		int num = spots.StripRows;
		for (int i = 0; i < ordered.Count; i++)
		{
			LobbyStrip lobbyStrip = ordered[i];
			if (!dictionary.TryGetValue(lobbyStrip.Id, out var value) || value.Count <= 0 || !value.Canvas.Alive)
			{
				continue;
			}
			GameObject root = value.Canvas.Root;
			if (num == 0)
			{
				if (root.activeSelf)
				{
					root.SetActive(value: false);
				}
				if (!value.Reported)
				{
					value.Reported = true;
					Plugin.Error("ui-lobby-strip-cannot-be-drawn-apparel", "Lobby strip '" + lobbyStrip.Id + "' has no row below APPAREL. Room to screen bottom: " + Log.Num(room) + ".");
				}
				continue;
			}
			num--;
			if (!root.activeSelf)
			{
				root.SetActive(value: true);
			}
			(float X, float Y) tuple = spots.At(index++, 0f);
			float item = tuple.X;
			float item2 = tuple.Y;
			Vector3 vector = new Vector3(origin.x + item + Plugin.OffsetX, origin.y + item2 + centre + Plugin.OffsetY, origin.z);
			Transform transform = root.transform;
			if (transform.localPosition != vector)
			{
				transform.localPosition = vector;
			}
			if (value.Dirty || value.Squash != spots.Squash)
			{
				value.Squash = spots.Squash;
				Draw(value, value.Count);
				value.Dirty = false;
			}
		}
	}

	private static bool Changed(Row row, LobbyStrip strip, IReadOnlyList<LobbyStripItem> items, int count, float left, float width, float height)
	{
		bool result = count != row.Count || left != row.Left || width != row.Width || height != row.Height;
		row.Count = count;
		row.Left = left;
		row.Width = width;
		row.Height = height;
		for (int i = 0; i < count; i++)
		{
			LobbyStripItem lobbyStripItem = items[i];
			string text = (lobbyStripItem.IsEmpty ? "" : lobbyStripItem.Text.In(strip.Mod.Texts));
			if ((object)lobbyStripItem.Icon != row.Icons[i] || !(text == row.Texts[i]) || lobbyStripItem.IsEmpty != row.Free[i])
			{
				row.Icons[i] = lobbyStripItem.Icon;
				row.Texts[i] = text;
				row.Free[i] = lobbyStripItem.IsEmpty;
				result = true;
			}
		}
		return result;
	}

	private static void Draw(Row row, int count)
	{
		MenuCanvas canvas = row.Canvas;
		float num = LobbyStripLayout.CellWidth(row.Width, count);
		float num2 = row.Height * row.Squash;
		canvas.Begin();
		for (int i = 0; i < count; i++)
		{
			float num3 = LobbyStripLayout.CellCentre(row.Left, num, i);
			Rect rect = new Rect(num3 - num / 2f, (0f - num2) / 2f, num, num2);
			if (row.Free[i])
			{
				canvas.Frame(rect, 12f, FreeLine);
				canvas.Rect(new Rect(num3 - 8f, -0.75f, 16f, 1.5f), FreeLine);
				canvas.Rect(new Rect(num3 - 0.75f, -8f, 1.5f, 16f), FreeLine);
				continue;
			}
			canvas.Plate(rect, 12f, Fill);
			canvas.Frame(rect, 12f, Line);
			canvas.Picture(UIKitSprites.CornerBand, new Rect(rect.XMin(), rect.YMax() - 24f, 24f, 24f), Band);
			Sprite sprite = row.Icons[i];
			Sprite sprite2 = ((sprite == null) ? null : IconSilhouette.Trimmed(sprite));
			if (sprite2 != null)
			{
				canvas.Icon(sprite2, Rect.MinMaxRect(rect.XMin() + 10f, rect.YMin() + 7f, rect.XMax() - 10f, rect.YMax() - 7f), Color.white);
			}
			else if (!string.IsNullOrEmpty(row.Texts[i]))
			{
				canvas.Text(row.Texts[i], num3, 0f, num2 * 0.3f, MenuLook.Line, HudAlign.Centre, num - 20f);
			}
		}
		canvas.End();
	}

	private static Row? Create(CM_LobbyScrollItem clothes, LobbyStrip strip)
	{
		SpriteRenderer componentInChildren = clothes.GetComponentInChildren<SpriteRenderer>(includeInactive: true);
		TextMeshPro componentInChildren2 = clothes.GetComponentInChildren<TextMeshPro>(includeInactive: true);
		if (componentInChildren == null || componentInChildren2 == null)
		{
			Plugin.Error("ui-lobby-strip-cannot-be-drawn-apparel", "Lobby strip '" + strip.Id + "' cannot be drawn: the APPAREL button has no sprite or text to copy.");
			return null;
		}
		MenuCanvas canvas = new MenuCanvas(clothes.transform.parent, "ForgeUI.LobbyStrip." + strip.Id, componentInChildren, componentInChildren2, MenuCanvas.TopOrder(clothes) + 1);
		return new Row
		{
			Canvas = canvas,
			Icons = new Sprite[strip.Max],
			Texts = new string[strip.Max],
			Free = new bool[strip.Max]
		};
	}
}
