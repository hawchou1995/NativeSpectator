using System;
using System.Collections.Generic;
using CellMenu;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using Player;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace ForgeUI;

internal static class LobbyButtons
{
	private sealed class Copy
	{
		internal GameObject Root;

		internal RouteKey Route;

		internal LobbyButtonSkin? Skin;

		internal string? Title;

		internal string? Note;

		internal string? Tip;

		internal bool Hover;

		internal bool ShownHover;

		internal bool Drawn;

		internal int Placed = -2;

		internal BoxCollider2D? Collider;

		internal Vector2 FullSize;

		internal Vector2 FullOffset;

		internal float Share = 1f;

		internal float Squash = 1f;
	}

	private sealed class Room
	{
		internal readonly CM_PlayerLobbyBar Bar;

		internal readonly System.Collections.Generic.Dictionary<string, Copy> Buttons = new System.Collections.Generic.Dictionary<string, Copy>();

		internal HudBox Panel;

		internal float Floor = float.NegativeInfinity;

		internal float Ceiling = float.PositiveInfinity;

		internal float RightEdge = float.PositiveInfinity;

		internal float TopRightEdge = float.PositiveInfinity;

		internal float At = float.NegativeInfinity;

		internal float Moving = float.NaN;

		internal Vector3 Seen = new Vector3(float.NaN, float.NaN, float.NaN);

		internal Room(CM_PlayerLobbyBar bar)
		{
			Bar = bar;
		}
	}

	private struct Extent
	{
		private float _left;

		private float _bottom;

		private float _right;

		private float _top;

		internal bool Any;

		internal HudBox Box
		{
			get
			{
				if (!Any)
				{
					return default(HudBox);
				}
				return new HudBox(_left, _bottom, _right, _top);
			}
		}

		internal void Add(HudBox box)
		{
			if (!(box.Width <= 0f) && !(box.Height <= 0f))
			{
				if (!Any)
				{
					float left = box.Left;
					float bottom = box.Bottom;
					float right = box.Right;
					float top = box.Top;
					_left = left;
					_bottom = bottom;
					_right = right;
					_top = top;
					Any = true;
				}
				else
				{
					_left = Math.Min(_left, box.Left);
					_bottom = Math.Min(_bottom, box.Bottom);
					_right = Math.Max(_right, box.Right);
					_top = Math.Max(_top, box.Top);
				}
			}
		}
	}

	private const float MeasureEvery = 0.5f;

	private const float MeasureMovingAfter = 3f;

	private static readonly Registry<LobbyButton> Registered = new Registry<LobbyButton>();

	private static readonly System.Collections.Generic.Dictionary<IntPtr, Room> Rooms = new System.Collections.Generic.Dictionary<IntPtr, Room>();

	private static readonly System.Collections.Generic.List<IntPtr> Gone = new System.Collections.Generic.List<IntPtr>();

	private static HudBox _box;

	private static LobbyButton[] _shown = Array.Empty<LobbyButton>();

	private static Copy[] _copies = Array.Empty<Copy>();

	private static string?[] _notes = Array.Empty<string>();

	private static LobbyArea[] _wanted = Array.Empty<LobbyArea>();

	private static int[] _area = Array.Empty<int>();

	private static int[] _row = Array.Empty<int>();

	private static float[] _widths = Array.Empty<float>();

	private static float[] _offsets = Array.Empty<float>();

	private static readonly int[] RowsUsed = new int[3];

	private static readonly LobbySpots[] Spots = new LobbySpots[3];

	private static readonly System.Collections.Generic.HashSet<(string, int)> Reported = new System.Collections.Generic.HashSet<(string, int)>();

	private static int _strips;

	private static float _room;

	private static readonly LobbySpots Unmeasured = new LobbySpots(int.MaxValue, 1f, 0f, -73f, -73f, 1f);

	internal static LobbyButton? Add(LobbyButton button)
	{
		string text = Registered.Add(button.Id, button);
		if (text == null)
		{
			return button;
		}
		Plugin.Error("ui-lobby-button-not-added", "Lobby button not added: " + text + ".");
		return null;
	}

	internal static void Remove(LobbyButton button)
	{
		if (!Registered.Remove(button.Id, button))
		{
			return;
		}
		foreach (Room value2 in Rooms.Values)
		{
			if (value2.Buttons.Remove(button.Id, out Copy value))
			{
				Destroy(value);
			}
		}
	}

	private static void Destroy(Copy copy)
	{
		Input.Unroute(copy.Route);
		if (copy.Root != null && !copy.Root.WasCollected)
		{
			copy.Root.SetActive(value: false);
			UnityEngine.Object.Destroy(copy.Root);
		}
	}

	private static bool ButtonBox(CM_LobbyScrollItem clothes, Vector3 origin, out HudBox box)
	{
		BoxCollider2D collider = clothes.m_collider;
		if (collider != null && collider.enabled && clothes.gameObject.activeInHierarchy)
		{
			HudBox box2 = Local(clothes.transform.parent, origin, collider.bounds);
			if (box2.Width > 1f && box2.Height > 1f)
			{
				_box = box2;
			}
		}
		box = _box;
		return box.Width > 1f;
	}

	private static HudBox Local(Transform parent, Vector3 origin, Bounds bounds)
	{
		Vector3 vector = parent.InverseTransformPoint(bounds.min) - origin;
		Vector3 vector2 = parent.InverseTransformPoint(bounds.max) - origin;
		return new HudBox(Math.Min(vector.x, vector2.x), Math.Min(vector.y, vector2.y), Math.Max(vector.x, vector2.x), Math.Max(vector.y, vector2.y));
	}

	internal static void Update()
	{
		bool flag = Registered.Ordered.Count != 0 || LobbyStrips.Any;
		if (!flag && Rooms.Count == 0)
		{
			return;
		}
		Gone.Clear();
		foreach (var (item, room2) in Rooms)
		{
			if (!flag || NativeObjects.Gone(room2.Bar))
			{
				Gone.Add(item);
			}
		}
		foreach (IntPtr item2 in Gone)
		{
			foreach (Copy value in Rooms[item2].Buttons.Values)
			{
				Destroy(value);
			}
			LobbyStrips.Forget(item2);
			Rooms.Remove(item2);
		}
		if (!flag)
		{
			return;
		}
		CM_PageLoadout current2 = CM_PageLoadout.Current;
		if (NativeObjects.Gone(current2) || !current2.m_isActive)
		{
			return;
		}
		Il2CppReferenceArray<CM_PlayerLobbyBar> playerLobbyBars = current2.m_playerLobbyBars;
		if (playerLobbyBars == null)
		{
			return;
		}
		for (int i = 0; i < playerLobbyBars.Length; i++)
		{
			CM_PlayerLobbyBar cM_PlayerLobbyBar = playerLobbyBars[i];
			if (!(cM_PlayerLobbyBar == null) && !cM_PlayerLobbyBar.WasCollected)
			{
				try
				{
					Sync(current2, cM_PlayerLobbyBar);
				}
				catch (Exception ex)
				{
					Plugin.Error("ui-lobby-buttons-failed-update", "Lobby buttons failed to update: " + ex);
				}
			}
		}
	}

	private static void Sync(CM_PageLoadout page, CM_PlayerLobbyBar bar)
	{
		CM_LobbyScrollItem clothesButton = bar.m_clothesButton;
		if (clothesButton == null || clothesButton.WasCollected)
		{
			Plugin.Error("ui-lobby-buttons-cannot-be-shown-lobby", "Lobby buttons cannot be shown: a lobby bar has no APPAREL button to copy.");
			return;
		}
		if (!Rooms.TryGetValue(bar.Pointer, out Room value))
		{
			value = (Rooms[bar.Pointer] = new Room(bar));
		}
		System.Collections.Generic.Dictionary<string, Copy> buttons = value.Buttons;
		Transform transform = clothesButton.transform;
		Vector3 localPosition = transform.localPosition;
		bool activeInHierarchy = clothesButton.gameObject.activeInHierarchy;
		bool activeInHierarchy2 = bar.gameObject.activeInHierarchy;
		RectTransform movingContentHolder = page.m_movingContentHolder;
		Vector3 position = transform.position;
		Vector3 vector = ((movingContentHolder != null) ? movingContentHolder.InverseTransformPoint(position) : position);
		bool num = Vec.SqrLength(vector - value.Seen) < 0.25f;
		value.Seen = vector;
		float unscaledTime = Time.unscaledTime;
		if (!num)
		{
			value.At = float.NegativeInfinity;
			if (float.IsNaN(value.Moving))
			{
				value.Moving = unscaledTime;
			}
			else if (activeInHierarchy2 && unscaledTime - value.Moving >= 3f)
			{
				value.Moving = unscaledTime;
				Measure(page, movingContentHolder, bar, clothesButton, localPosition, value);
			}
		}
		else
		{
			value.Moving = float.NaN;
			if (activeInHierarchy2 && unscaledTime - value.At >= 0.5f)
			{
				value.At = unscaledTime;
				Measure(page, movingContentHolder, bar, clothesButton, localPosition, value);
			}
		}
		int num2 = 0;
		System.Collections.Generic.IReadOnlyList<LobbyButton> ordered = Registered.Ordered;
		Grow(ordered.Count);
		for (int i = 0; i < ordered.Count; i++)
		{
			LobbyButton lobbyButton = ordered[i];
			if (!Registered.Contains(lobbyButton.Id, lobbyButton))
			{
				continue;
			}
			bool flag;
			try
			{
				flag = (activeInHierarchy || lobbyButton.WithoutApparel) && (lobbyButton.Visible?.Invoke(bar) ?? (bar.m_player != null && bar.m_player.IsLocal));
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-lobby-button-visibility-check-failed", "Lobby button '" + lobbyButton.Id + "' visibility check failed: " + ex);
				flag = false;
			}
			if (!Registered.Contains(lobbyButton.Id, lobbyButton))
			{
				continue;
			}
			string text = null;
			if (flag)
			{
				text = NoteThisFrame(lobbyButton);
			}
			if (!Registered.Contains(lobbyButton.Id, lobbyButton))
			{
				continue;
			}
			if (!buttons.TryGetValue(lobbyButton.Id, out var value2) || value2.Root == null || value2.Root.WasCollected)
			{
				if (value2 != null)
				{
					Destroy(value2);
				}
				value2 = (buttons[lobbyButton.Id] = Create(bar, clothesButton, lobbyButton));
			}
			if (!flag)
			{
				if (value2.Root.activeSelf)
				{
					value2.Root.SetActive(value: false);
				}
			}
			else
			{
				_shown[num2] = lobbyButton;
				_copies[num2] = value2;
				_notes[num2] = text;
				_wanted[num2] = lobbyButton.Area;
				num2++;
			}
		}
		HudBox box;
		bool flag2 = ButtonBox(clothesButton, localPosition, out box);
		for (int j = 0; j < num2; j++)
		{
			_widths[j] = (flag2 ? LobbyLayout.Width(_shown[j].Width, box.Width) : 1f);
		}
		_strips = 0;
		try
		{
			_strips = LobbyStrips.Collect(bar, clothesButton, flag2 && activeInHierarchy2, box);
		}
		catch (Exception ex2)
		{
			Plugin.Error("ui-lobby-strips-failed-update", "Lobby strip collection failed: " + ex2);
		}
		if (flag2)
		{
			Spots[1] = LobbyLayout.Spots(LobbyArea.Right, box, value.Panel, value.Floor, value.Ceiling, value.RightEdge);
			Spots[2] = LobbyLayout.Spots(LobbyArea.Top, box, value.Panel, value.Floor, value.Ceiling, value.TopRightEdge);
			Spots[0] = LobbyLayout.Below(box, float.NegativeInfinity, 0, 0);
			LobbyLayout.Assign(_wanted, _widths, num2, Spots, _area, _row, _offsets, RowsUsed);
			_room = box.Bottom - value.Floor;
			Spots[0] = LobbyLayout.Below(box, value.Floor, RowsUsed[0] + _strips, _strips);
		}
		else
		{
			Spots[0] = Unmeasured;
			Spots[1] = (Spots[2] = default(LobbySpots));
			_room = float.PositiveInfinity;
		}
		LobbyLayout.Assign(_wanted, _widths, num2, Spots, _area, _row, _offsets, RowsUsed);
		if (_strips != 0)
		{
			try
			{
				LobbyStrips.Place(bar.Pointer, localPosition, (box.Bottom + box.Top) / 2f, Spots[0], RowsUsed[0], _room);
			}
			catch (Exception ex3)
			{
				Plugin.Error("ui-lobby-strips-failed-update", "Lobby strips failed to update: " + ex3);
			}
		}
		Vector3 localScale = transform.localScale;
		for (int k = 0; k < num2; k++)
		{
			LobbyButton lobbyButton2 = _shown[k];
			Copy copy2 = _copies[k];
			int num3 = _area[k];
			if (num3 != copy2.Placed)
			{
				if (num3 != (int)lobbyButton2.Area && Reported.Add((lobbyButton2.Id, num3)))
				{
					if (num3 < 0)
					{
						Plugin.Error("ui-lobby-button-does-not-fit", "Lobby button '" + lobbyButton2.Id + "' is not shown: no lobby area has room for it on this screen" + RoomOf(lobbyButton2) + ".");
					}
					else
					{
						string[] obj = new string[14]
						{
							"Lobby button '",
							lobbyButton2.Id,
							"' has no room in the ",
							lobbyButton2.Area.ToString(),
							" area on this screen; it is shown in the ",
							null,
							null,
							null,
							null,
							null,
							null,
							null,
							null,
							null
						};
						LobbyArea lobbyArea = (LobbyArea)num3;
						obj[5] = lobbyArea.ToString();
						obj[6] = " area, row ";
						obj[7] = _row[k].ToString();
						obj[8] = ", ";
						obj[9] = Log.Num(_offsets[k]);
						obj[10] = " from its left, at scale ";
						obj[11] = Log.Num(Spots[num3].Scale);
						obj[12] = RoomOf(lobbyButton2);
						obj[13] = ".";
						Plugin.Error("ui-lobby-button-moved-to-another-area", string.Concat(obj));
					}
				}
				copy2.Placed = num3;
			}
			if (num3 < 0)
			{
				if (copy2.Root.activeSelf)
				{
					copy2.Root.SetActive(value: false);
				}
				continue;
			}
			if (!copy2.Root.activeSelf)
			{
				copy2.Root.SetActive(value: true);
			}
			LobbySpots lobbySpots = Spots[num3];
			(float X, float Y) tuple = lobbySpots.At(_row[k], _offsets[k]);
			float item = tuple.X;
			float item2 = tuple.Y;
			Transform transform2 = copy2.Root.transform;
			Vector3 vector2 = new Vector3(localPosition.x + item + Plugin.OffsetX, localPosition.y + item2 + Plugin.OffsetY, localPosition.z);
			if (transform2.localPosition != vector2)
			{
				transform2.localPosition = vector2;
			}
			Vector3 vector3 = localScale * lobbySpots.Scale;
			if (transform2.localScale != vector3)
			{
				transform2.localScale = vector3;
			}
			if (flag2)
			{
				Shape(copy2, _widths[k] / box.Width, lobbySpots.Squash);
			}
			string text2 = _notes[k];
			string shownTitle = lobbyButton2.ShownTitle;
			string text3 = (copy2.Hover ? lobbyButton2.ShownTooltip : null);
			if (!copy2.Drawn || !(copy2.Title == shownTitle) || !(copy2.Note == text2) || copy2.ShownHover != copy2.Hover || !(copy2.Tip == text3))
			{
				copy2.Skin?.Draw(shownTitle, text2, copy2.Hover, text3);
				copy2.Title = shownTitle;
				copy2.Note = text2;
				copy2.Tip = text3;
				copy2.ShownHover = copy2.Hover;
				copy2.Drawn = true;
			}
		}
		Array.Clear(_shown, 0, num2);
		Array.Clear(_copies, 0, num2);
		Array.Clear(_notes, 0, num2);
	}

	private static string RoomOf(LobbyButton button)
	{
		LobbySpots lobbySpots = Spots[(int)button.Area];
		LobbySpots lobbySpots2 = Spots[0];
		return " (its " + button.Area.ToString() + " area has " + lobbySpots.Rows + " row(s), each " + Log.Num(lobbySpots.Length) + " long; under APPAREL " + Log.Num(_room) + " down to the screen's bottom, " + lobbySpots2.Rows + " row(s) for buttons and " + lobbySpots2.StripRows + " of " + _strips + " for lobby strips, " + Log.Num(0f - lobbySpots2.StepY) + " apart, rows " + Log.Num(lobbySpots2.Squash) + " of their height)";
	}

	private static void Shape(Copy copy, float share, float squash)
	{
		if (!(Math.Abs(copy.Share - share) < 0.0001f) || !(Math.Abs(copy.Squash - squash) < 0.0001f))
		{
			copy.Share = share;
			copy.Squash = squash;
			BoxCollider2D collider = copy.Collider;
			if (collider != null)
			{
				float num = copy.FullOffset.x - copy.FullSize.x / 2f;
				collider.size = new Vector2(copy.FullSize.x * share, copy.FullSize.y * squash);
				collider.offset = new Vector2(num + copy.FullSize.x * share / 2f, copy.FullOffset.y);
			}
			copy.Skin?.Shape(share, squash);
			copy.Drawn = false;
		}
	}

	private static void Grow(int count)
	{
		if (_shown.Length < count)
		{
			_shown = new LobbyButton[count];
			_copies = new Copy[count];
			_notes = new string[count];
			_wanted = new LobbyArea[count];
			_area = new int[count];
			_row = new int[count];
			_widths = new float[count];
			_offsets = new float[count];
		}
	}

	private static void Measure(CM_PageLoadout page, Transform? holder, CM_PlayerLobbyBar bar, CM_LobbyScrollItem clothes, Vector3 origin, Room room)
	{
		Transform parent = clothes.transform.parent;
		Extent extent = default(Extent);
		if (clothes.m_collider != null && clothes.m_collider.enabled)
		{
			extent.Add(Local(parent, origin, clothes.m_collider.bounds));
		}
		Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, CM_InventorySlotItem> inventorySlotItems = bar.m_inventorySlotItems;
		if (inventorySlotItems != null)
		{
			Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, CM_InventorySlotItem>.ValueCollection.Enumerator enumerator = inventorySlotItems.Values.GetEnumerator();
			while (enumerator.MoveNext())
			{
				CM_InventorySlotItem current = enumerator.Current;
				if (current != null && current.gameObject.activeInHierarchy && current.m_collider != null && current.m_collider.enabled)
				{
					extent.Add(Local(parent, origin, current.m_collider.bounds));
				}
			}
		}
		CM_BoosterImplantSlotHolder boosterImplantSlotHolder = bar.m_boosterImplantSlotHolder;
		if (boosterImplantSlotHolder != null && boosterImplantSlotHolder.gameObject.activeInHierarchy)
		{
			foreach (BoxCollider2D componentsInChild in boosterImplantSlotHolder.GetComponentsInChildren<BoxCollider2D>(includeInactive: false))
			{
				if (componentsInChild.enabled)
				{
					extent.Add(Local(parent, origin, componentsInChild.bounds));
				}
			}
		}
		if (TextBox(bar.m_weaponsHeaderText, parent, origin, out var box))
		{
			extent.Add(box);
		}
		if (TextBox(bar.m_boosterImplantsHeaderText, parent, origin, out box))
		{
			extent.Add(box);
		}
		room.Panel = extent.Box;
		float num = float.PositiveInfinity;
		float ceiling = float.PositiveInfinity;
		room.Floor = float.NegativeInfinity;
		Vector2 screenResVec = page.m_screenResVec2;
		float num2 = ((holder != null) ? holder.localScale.x : 0f);
		if (holder != null && num2 > 0f && screenResVec.x > 0f && screenResVec.y > 0f && float.IsFinite(screenResVec.x + screenResVec.y + num2))
		{
			Vector3 vector = new Vector3(screenResVec.x / 2f / num2 - 30f, screenResVec.y / 2f / num2 - 30f, 0f);
			Vector3 vector2 = parent.InverseTransformPoint(holder.TransformPoint(-vector)) - origin;
			Vector3 vector3 = parent.InverseTransformPoint(holder.TransformPoint(vector)) - origin;
			room.Floor = Math.Min(vector2.y, vector3.y);
			ceiling = Math.Max(vector2.y, vector3.y);
			num = Math.Max(vector2.x, vector3.x);
		}
		else
		{
			Plugin.Error("ui-lobby-buttons-failed-update", $"Cannot measure lobby bounds: page {screenResVec.x} x {screenResVec.y}, content scale {num2}.");
		}
		room.Ceiling = ceiling;
		if (extent.Any)
		{
			if (TextBox(bar.m_nickText, parent, origin, out var box2) && box2.Bottom >= extent.Box.Top)
			{
				room.Ceiling = Math.Min(room.Ceiling, box2.Bottom);
			}
			if (TextBox(bar.m_statusText, parent, origin, out var box3) && box3.Bottom >= extent.Box.Top)
			{
				room.Ceiling = Math.Min(room.Ceiling, box3.Bottom);
			}
		}
		room.RightEdge = (room.TopRightEdge = num);
		CM_PlayerLobbyBar cM_PlayerLobbyBar = NextBar(page, bar);
		if (cM_PlayerLobbyBar != null && extent.Any)
		{
			float x = parent.InverseTransformVector(new Vector3(cM_PlayerLobbyBar.transform.position.x - bar.transform.position.x, 0f, 0f)).x;
			room.RightEdge = Math.Min(num, extent.Box.Left + x - 18f);
			room.TopRightEdge = room.RightEdge;
			if (TextBox(cM_PlayerLobbyBar.m_nickText, parent, origin, out var box4))
			{
				room.TopRightEdge = Math.Min(room.TopRightEdge, box4.Left - 18f);
			}
			if (TextBox(cM_PlayerLobbyBar.m_statusText, parent, origin, out var box5))
			{
				room.TopRightEdge = Math.Min(room.TopRightEdge, box5.Left - 18f);
			}
		}
	}

	private static CM_PlayerLobbyBar? NextBar(CM_PageLoadout page, CM_PlayerLobbyBar bar)
	{
		Il2CppReferenceArray<CM_PlayerLobbyBar> playerLobbyBars = page.m_playerLobbyBars;
		if (playerLobbyBars == null)
		{
			return null;
		}
		float x = bar.transform.position.x;
		CM_PlayerLobbyBar result = null;
		float num = float.PositiveInfinity;
		for (int i = 0; i < playerLobbyBars.Length; i++)
		{
			CM_PlayerLobbyBar cM_PlayerLobbyBar = playerLobbyBars[i];
			if (!(cM_PlayerLobbyBar == null) && !cM_PlayerLobbyBar.WasCollected && !(cM_PlayerLobbyBar.Pointer == bar.Pointer))
			{
				float num2 = cM_PlayerLobbyBar.transform.position.x - x;
				if (num2 > 0.001f && num2 < num)
				{
					num = num2;
					result = cM_PlayerLobbyBar;
				}
			}
		}
		return result;
	}

	private static bool TextBox(TextMeshPro? text, Transform parent, Vector3 origin, out HudBox box)
	{
		box = default(HudBox);
		if (text == null || text.WasCollected || !text.gameObject.activeInHierarchy || string.IsNullOrEmpty(text.text))
		{
			return false;
		}
		MeshRenderer component = text.GetComponent<MeshRenderer>();
		if (component == null || !component.enabled)
		{
			return false;
		}
		box = Local(parent, origin, component.bounds);
		if (box.Width > 1f)
		{
			return box.Height > 1f;
		}
		return false;
	}

	private static string? NoteThisFrame(LobbyButton button)
	{
		if (button.Note == null)
		{
			return null;
		}
		if (button.NoteFrame == Time.frameCount)
		{
			return button.NoteValue;
		}
		button.NoteFrame = Time.frameCount;
		try
		{
			button.NoteValue = button.Note();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-lobby-button-note-failed", "Lobby button '" + button.Id + "' note failed: " + ex);
			button.NoteValue = null;
		}
		return button.NoteValue;
	}

	private static Copy Create(CM_PlayerLobbyBar bar, CM_LobbyScrollItem clothes, LobbyButton button)
	{
		LobbyButton button2 = button;
		CM_PlayerLobbyBar bar2 = bar;
		GameObject gameObject = UnityEngine.Object.Instantiate(clothes.gameObject, clothes.transform.parent);
		gameObject.name = "ForgeUI.LobbyButton." + button2.Id;
		NativeUi.StripLocalization(gameObject);
		CM_LobbyScrollItem cM_LobbyScrollItem = gameObject.GetComponent<CM_LobbyScrollItem>() ?? throw new InvalidOperationException("the APPAREL button copy has no CM_LobbyScrollItem");
		cM_LobbyScrollItem.m_onBtnPress = new UnityEvent();
		cM_LobbyScrollItem.m_parentBar = clothes.m_parentBar;
		Copy copy = new Copy
		{
			Root = gameObject,
			Collider = (cM_LobbyScrollItem.m_collider ?? cM_LobbyScrollItem.GetComponent<BoxCollider2D>())
		};
		if (copy.Collider != null)
		{
			Copy copy2 = copy;
			Copy copy3 = copy;
			Vector2 size = copy.Collider.size;
			Vector2 offset = copy.Collider.offset;
			copy2.FullSize = size;
			copy3.FullOffset = offset;
		}
		copy.Skin = LobbyButtonSkin.On(cM_LobbyScrollItem);
		copy.Route = Input.Route(cM_LobbyScrollItem, delegate
		{
			try
			{
				button2.OnClick(bar2);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-lobby-button-click-failed", "Lobby button '" + button2.Id + "' click failed: " + ex);
			}
		}, delegate(bool inside)
		{
			copy.Hover = inside;
		});
		return copy;
	}
}
