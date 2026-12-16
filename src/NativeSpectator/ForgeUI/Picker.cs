using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CellMenu;
using ForgeCore;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace ForgeUI;

internal sealed class Picker
{
	[PatchGroup(PatchGroup.Picker)]
	[HarmonyPatch(typeof(CM_PlayerLobbyBar), "HidePopup")]
	private static class BarHidePopup
	{
		[HarmonyPostfix]
		private static void Postfix(CM_PlayerLobbyBar __instance)
		{
			Picker current = Current;
			if (current != null && !current._opening && !(current._bar.Pointer != __instance.Pointer))
			{
				current.TakeDown(closing: true, _closing ?? "native-hide");
			}
		}
	}

	[PatchGroup(PatchGroup.Picker)]
	[HarmonyPatch]
	private static class BarShowOwnPopup
	{
		private static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(CM_PlayerLobbyBar), "ShowWeaponSelectionPopup");
			yield return AccessTools.Method(typeof(CM_PlayerLobbyBar), "ShowClothesSelect");
			yield return AccessTools.Method(typeof(CM_PlayerLobbyBar), "ShowBoosterImplantTeamView");
			foreach (MethodInfo declaredMethod in AccessTools.GetDeclaredMethods(typeof(CM_PlayerLobbyBar)))
			{
				if (declaredMethod.Name == "ShowBoosterImplantSelect")
				{
					yield return declaredMethod;
				}
			}
		}

		[HarmonyPrefix]
		private static void Prefix(CM_PlayerLobbyBar __instance, MethodBase __originalMethod)
		{
			try
			{
				Picker current = Current;
				if (current != null && !current._opening)
				{
					current.TakeDown(closing: false, "game-popup " + __originalMethod.Name);
				}
				if (__instance.m_popupScrollWindow != null)
				{
					DropDeadItems(__instance.m_popupScrollWindow);
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-preparing-games-own-pop-up-failed", "Preparing the game's own pop-up failed: " + ex);
			}
		}
	}

	private const float NativeWindowY = 350f;

	private const float Gap = 12f;

	private const float ContentPadding = 5f;

	private const float ColumnPadding = 14f;

	private const float TileGap = 10f;

	private const float TitleHeight = 52f;

	private const float MaxTile = 140f;

	private const float ListGap = 30f;

	private const float PickerWidth = 1380f;

	private const float TileWidth = 330f;

	private const int MaxTabs = 5;

	private const float TabGap = 4f;

	private const float TabReach = 6f;

	private const float ListInset = 8f;

	private static PickerSource? _lastClosed;

	private static int _closedFrame = -1;

	private static bool _sweep;

	private static long _openRequest;

	private static string? _closing;

	private static readonly System.Collections.Generic.List<GameObject> Dying = new System.Collections.Generic.List<GameObject>();

	private readonly CM_PlayerLobbyBar _bar;

	private readonly CM_ScrollWindow _window;

	private readonly GameObject _column;

	private readonly GameObject _decoration;

	private readonly GameObject _cardPrefab;

	private readonly System.Collections.Generic.List<(CM_LobbyScrollItem Item, PickerSlotSkin? Skin, RouteKey Route)> _slots = new System.Collections.Generic.List<(CM_LobbyScrollItem, PickerSlotSkin, RouteKey)>();

	private readonly System.Collections.Generic.List<(CM_LobbyScrollItem Card, int Entry, PickerRowSkin? Skin, RouteKey Route)> _entryCards = new System.Collections.Generic.List<(CM_LobbyScrollItem, int, PickerRowSkin, RouteKey)>();

	private readonly PickerTabsSkin _tabSkin = new PickerTabsSkin();

	private readonly System.Collections.Generic.List<(Transform Header, Vector3 Place)> _lifted = new System.Collections.Generic.List<(Transform, Vector3)>();

	private PickerColumnSkin? _columnSkin;

	private PickerDetailSkin? _detail;

	private IntPtr _detailBox;

	private Rect _tile;

	private CM_Item? _columnHitArea;

	private RouteKey _columnRoute;

	private Rect _columnBox;

	private Rect _upStrip;

	private Rect _downStrip;

	private float _tilesTop;

	private int _slotFirst;

	private int _slotRows = int.MaxValue;

	private int _revealed = -1;

	private CM_Item? _scrollUp;

	private CM_Item? _scrollDown;

	private RouteKey _scrollUpRoute;

	private RouteKey _scrollDownRoute;

	private readonly Vector3 _windowScale;

	private readonly Vector3 _windowPosition;

	private Vector2 _pinned;

	private bool _opening;

	private bool _disposed;

	private int _slot;

	private int _tab = -1;

	private int _focus = -1;

	private string? _warning;

	private string[] _tabs = Array.Empty<string>();

	private int _entriesTab = -2;

	private bool _hasClear;

	private string? _slotsHeader;

	private System.Collections.Generic.IReadOnlyList<UIControl>? _controls;

	private int _drag = -1;

	private float _listRight = float.PositiveInfinity;

	private PickerFrameSkin? _frame;

	private CM_Item? _gear;

	private CM_Item? _titleBar;

	private RouteKey _gearRoute;

	private RouteKey _barRoute;

	private bool _settings;

	private bool _more;

	private PickerPanel? _panel;

	private PickerInfo? _info;

	private PickerPanelView _view = new PickerPanelView
	{
		Focus = -1,
		Drag = -1
	};

	private readonly System.Collections.Generic.List<PickerHit> _hits = new System.Collections.Generic.List<PickerHit>();

	private readonly System.Collections.Generic.List<(CM_Item Item, RouteKey Route)> _hitAreas = new System.Collections.Generic.List<(CM_Item, RouteKey)>();

	private Rect _dragTrack;

	private Transform? _detailSpace;

	private bool _grid;

	private float _pitch;

	private Rect _rowBox;

	private float _cellSpan;

	private string _lastPress = "none";

	private int _lastPressFrame = -1;

	private (int Slot, int Tab, int First, int Last, int FirstSlot, int LastSlot) _told = (Slot: -1, Tab: -1, First: 0, Last: -1, FirstSlot: 0, LastSlot: -1);

	private const float ScrollStrip = 24f;

	private const float TitleBar = 50f;

	private const float CloseRoom = 64f;

	private const float GridGap = 14f;

	internal static Picker? Current { get; private set; }

	internal PickerSource Source { get; }

	private int Focus => _focus;

	internal static void Toggle(CM_PlayerLobbyBar bar, PickerSource source)
	{
		if (Current?.Source == source || (_closedFrame == Time.frameCount && _lastClosed == source))
		{
			Close("toggle");
		}
		else
		{
			Open(bar, source);
		}
	}

	internal static void Open(CM_PlayerLobbyBar bar, PickerSource source)
	{
		PatchGroups.Ensure(PatchGroup.Picker);
		long num = ++_openRequest;
		Close("reopen");
		if (num != _openRequest)
		{
			return;
		}
		try
		{
			new Picker(bar, source);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picker-could-not-be-opened", "The picker could not be opened: " + ex);
			if (num == _openRequest && Current != null)
			{
				Close("open-failed");
			}
		}
	}

	internal static void Close(string via)
	{
		Picker current = Current;
		if (current == null)
		{
			return;
		}
		_closing = via;
		try
		{
			current._bar.HidePopup();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-hiding-picker-failed", "Hiding the picker failed: " + ex);
		}
		finally
		{
			_closing = null;
		}
		current.TakeDown(closing: true, via);
	}

	internal static void Tick()
	{
		Current?.Watch();
		if (Time.frameCount == _closedFrame)
		{
			return;
		}
		_lastClosed = null;
		if (_sweep)
		{
			_sweep = false;
			IconSilhouette.Sweep();
		}
		foreach (GameObject item in Dying)
		{
			if (item != null && !item.WasCollected)
			{
				UnityEngine.Object.Destroy(item);
			}
		}
		Dying.Clear();
	}

	internal static void Pin()
	{
		Picker current = Current;
		if (current == null || current._disposed || current._opening)
		{
			return;
		}
		try
		{
			current.HoldStill();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-holding-picker-place-failed", "Holding the picker in place failed: " + ex);
		}
	}

	private Picker(CM_PlayerLobbyBar bar, PickerSource source)
	{
		_bar = bar;
		Source = source;
		Current = this;
		_opening = true;
		_window = bar.m_popupScrollWindow ?? throw new InvalidOperationException("the bar has no loadout pop-up window");
		_cardPrefab = bar.m_scrollWindowCardPrefab ?? throw new InvalidOperationException("the bar has no card prefab");
		GameObject newPrefab = bar.m_popupInfoBoxWeaponPrefab ?? throw new InvalidOperationException("the bar has no weapon info box prefab");
		Vector2 size = new Vector2(1380f, CM_PlayerLobbyBar.POPUP_HEIGHT);
		_windowScale = _window.transform.localScale;
		_windowPosition = _window.transform.localPosition;
		_slot = Math.Clamp(source.FirstSlot(), 0, Math.Max(0, source.SlotCount - 1));
		_window.hasInfoBox = true;
		_window.m_infoBoxWidth = CM_PlayerLobbyBar.WEAPON_INFOBOX_WIDTH;
		_window.RespawnInfoBoxFromPrefab(newPrefab);
		DropDeadItems(_window);
		_window.SetSize(size);
		_window.SetPosition(new Vector2(0f, 350f));
		_column = new GameObject("ForgeUI.PickerSlots")
		{
			layer = _window.gameObject.layer
		};
		_column.transform.SetParent(_window.transform, worldPositionStays: false);
		_decoration = new GameObject("ForgeUI.ColumnDecoration")
		{
			layer = _column.layer
		};
		_decoration.transform.SetParent(_column.transform, worldPositionStays: false);
		Refresh();
		bar.ShowPopup();
		LayOutColumn(out var columnLeft);
		Fit(columnLeft);
		_window.UpdatePopupChildItems();
		SettleLayout();
		if (_grid)
		{
			Grid();
		}
		_opening = false;
		DrawSlots();
		DrawRows();
		DrawFrame();
		Info();
		PickerSkin.Clip(_window);
	}

	private void Watch()
	{
		if (_disposed || _opening)
		{
			return;
		}
		if (_window == null || _window.WasCollected)
		{
			TakeDown(closing: false, "window-gone");
			return;
		}
		if (!_window.gameObject.activeInHierarchy)
		{
			Close("window-hidden");
			return;
		}
		if (_controls != null || _view.Drag >= 0)
		{
			Adjust();
		}
		WheelSlots();
		Cull();
	}

	private void Cull()
	{
		RectTransform clipRect = _window.m_clipRect;
		if (clipRect == null)
		{
			return;
		}
		Rect rect = clipRect.rect;
		float y = clipRect.TransformPoint(new Vector3(rect.center.x, rect.yMin, 0f)).y;
		float y2 = clipRect.TransformPoint(new Vector3(rect.center.x, rect.yMax, 0f)).y;
		float bottom = Math.Min(y, y2);
		float top = Math.Max(y, y2);
		bool flag = false;
		int num = int.MaxValue;
		int num2 = -1;
		foreach (var entryCard in _entryCards)
		{
			int item = entryCard.Entry;
			PickerRowSkin item2 = entryCard.Skin;
			if (item2 != null)
			{
				flag |= item2.Cull(bottom, top, out var shown);
				if (shown && item >= 0)
				{
					num = Math.Min(num, item);
					num2 = Math.Max(num2, item);
				}
			}
		}
		if (_controls != null || num > num2)
		{
			num = 0;
			num2 = -1;
		}
		TellShown(num, num2);
		if (flag != _more)
		{
			_more = flag;
			_frame?.ShowMore(flag);
		}
	}

	private void TellShown(int first, int last)
	{
		int item = ((_slotRows >= _slots.Count - _slotFirst) ? (_slots.Count - 1) : (_slotFirst + _slotRows - 1));
		(int, int, int, int, int, int) tuple = (_slot, _tab, first, last, _slotFirst, item);
		(int, int, int, int, int, int) tuple2 = tuple;
		(int, int, int, int, int, int) told = _told;
		if (tuple2.Item1 == told.Item1 && tuple2.Item2 == told.Item2 && tuple2.Item3 == told.Item3 && tuple2.Item4 == told.Item4 && tuple2.Item5 == told.Item5 && tuple2.Item6 == told.Item6)
		{
			return;
		}
		_told = tuple;
		try
		{
			Source.Shown(tuple.Item1, tuple.Item2, first, last, tuple.Item5, tuple.Item6);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picker-source-failed-describe-cards", "Picker source " + Source.GetType().FullName + " failed on the cards in view: " + ex);
		}
	}

	private void Adjust()
	{
		try
		{
			if (_view.Drag >= 0)
			{
				if (Held())
				{
					FollowPanel();
					return;
				}
				_view.Drag = -1;
				RedrawPanel();
			}
			else
			{
				if (_controls == null)
				{
					return;
				}
				if (_drag >= 0)
				{
					if (Held())
					{
						Follow(_drag);
						return;
					}
					_drag = -1;
					DrawControls();
				}
				else if (_focus >= 0 && _focus < _controls.Count)
				{
					int num = (Down(KeyCode.RightArrow, InputAction.ScrollItemRight) ? 1 : 0) - (Down(KeyCode.LeftArrow, InputAction.ScrollItemLeft) ? 1 : 0);
					if (num != 0 && _controls[_focus].Move(num))
					{
						DrawControls();
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picker-control-failed", "A control of picker source " + Source.GetType().FullName + " failed: " + ex);
		}
	}

	private static bool Held()
	{
		if (!UnityEngine.Input.GetMouseButton(0))
		{
			return InputMapper.GetButton?.Invoke(InputAction.MenuClick, Frame.Focus) ?? false;
		}
		return true;
	}

	private static bool Down(KeyCode key, InputAction action)
	{
		if (!UnityEngine.Input.GetKeyDown(key))
		{
			return InputMapper.GetButtonDown?.Invoke(action, Frame.Focus) ?? false;
		}
		return true;
	}

	private void Grab(int entry)
	{
		if (_controls != null && entry >= 0 && entry < _controls.Count)
		{
			_focus = entry;
			_warning = null;
			if (_controls[entry].Drags)
			{
				_drag = entry;
			}
			Follow(entry);
			DrawRows();
			Info();
		}
	}

	private void Follow(int entry)
	{
		if (_controls != null && entry < _controls.Count && entry < _entryCards.Count)
		{
			PickerRowSkin item = _entryCards[entry].Skin;
			if (item != null && Press(_controls[entry], item.Space, item.Active))
			{
				DrawControls();
			}
		}
	}

	private void FollowPanel()
	{
		PickerPanel panel = _panel;
		int num = ((_view.Drag >= 0) ? _view.Drag : _view.Focus);
		if (!(_detailSpace == null) && panel != null && num >= 0 && num < panel.ControlCount && Press(panel.Control(num), _detailSpace, _dragTrack))
		{
			RedrawPanel();
		}
	}

	private static bool Press(UIControl control, Transform space, Rect track)
	{
		CM_PageLoadout current = CM_PageLoadout.Current;
		CM_Cursor cM_Cursor = ((current == null) ? null : current.m_cursor);
		if (cM_Cursor == null)
		{
			return false;
		}
		float num = track.XMin();
		float num2 = track.Width();
		if (num2 <= 0f)
		{
			return false;
		}
		return control.Press((space.InverseTransformPoint(cM_Cursor.transform.position).x - num) / num2);
	}

	private void Fit(float blockLeft)
	{
		SpriteRenderer obj = _window.m_background ?? throw new InvalidOperationException("the pop-up window has no background");
		Transform transform = _window.transform;
		float item = LocalBounds(obj.bounds, transform).Left;
		float high = item + 1380f;
		float pOPUP_WIDTH = CM_PlayerLobbyBar.POPUP_WIDTH;
		Vector3 vector = PanOffset(transform.parent);
		(float Scale, float Origin) tuple = PickerFit.Fit(blockLeft, high, (0f - pOPUP_WIDTH) / 2f, pOPUP_WIDTH / 2f);
		float item2 = tuple.Scale;
		float item3 = tuple.Origin;
		float y = transform.localPosition.y;
		transform.localScale = _windowScale * item2;
		_pinned = new Vector2(item3, y);
		transform.localPosition = new Vector3(item3 - vector.x, y - vector.y, transform.localPosition.z);
	}

	private Vector3 PanOffset(Transform? parent)
	{
		if (!(parent == null))
		{
			return PagePan.Offset(CM_PageLoadout.Current, _window.transform);
		}
		return Vector3.zero;
	}

	private void HoldStill()
	{
		if (!(_window == null) && !_window.WasCollected)
		{
			Transform transform = _window.transform;
			Vector3 vector = PanOffset(transform.parent);
			Vector3 vector2 = new Vector3(_pinned.x - vector.x, _pinned.y - vector.y, transform.localPosition.z);
			if (transform.localPosition != vector2)
			{
				transform.localPosition = vector2;
			}
		}
	}

	private void SettleLayout()
	{
		float? num = _window.m_background?.bounds.max.y;
		if (!num.HasValue)
		{
			return;
		}
		float y = _window.transform.lossyScale.y;
		Il2CppReferenceArray<CM_ScrollWindowHeader> headers = _window.m_headers;
		float num2 = 0f;
		if (headers != null)
		{
			foreach (CM_ScrollWindowHeader item in headers)
			{
				BoxCollider2D boxCollider2D = item?.GetComponentInChildren<BoxCollider2D>(includeInactive: true);
				if (boxCollider2D != null)
				{
					num2 = Math.Max(num2, num.Value + 10f * y - WorldY(boxCollider2D, topEdge: false));
				}
			}
		}
		if (num2 > 0f && headers != null)
		{
			foreach (CM_ScrollWindowHeader item2 in headers)
			{
				if (!(item2 == null))
				{
					Transform t = item2.transform;
					if (!_lifted.Exists(((Transform Header, Vector3 Place) l) => l.Header.Pointer == t.Pointer))
					{
						_lifted.Add((t, t.localPosition));
					}
					t.position += new Vector3(0f, num2, 0f);
				}
			}
		}
		BoxCollider2D boxCollider2D2 = ((_entryCards.Count > 0) ? _entryCards[0].Card.GetComponentInChildren<BoxCollider2D>(includeInactive: true) : null);
		float num3 = ((boxCollider2D2 == null) ? 0f : (WorldY(boxCollider2D2, topEdge: true) - (num.Value - 8f * y)));
		if (!(num3 <= 0f))
		{
			Transform transform = _window.m_contentContainer.transform;
			float y2 = transform.parent.InverseTransformVector(new Vector3(0f, 0f - num3, 0f)).y;
			transform.position += new Vector3(0f, 0f - num3, 0f);
			Vector3 originalContentPosition = _window.m_originalContentPosition;
			originalContentPosition.y += y2;
			_window.m_originalContentPosition = originalContentPosition;
		}
	}

	private static float WorldY(BoxCollider2D box, bool topEdge)
	{
		return box.transform.TransformPoint(new Vector3(0f, box.offset.y + (topEdge ? 1f : (-1f)) * box.size.y / 2f, 0f)).y;
	}

	private static (float Left, float Right, float Bottom, float Top) LocalBounds(Bounds bounds, Transform t)
	{
		Vector3 vector = t.InverseTransformPoint(bounds.min);
		Vector3 vector2 = t.InverseTransformPoint(bounds.max);
		return (Left: Math.Min(vector.x, vector2.x), Right: Math.Max(vector.x, vector2.x), Bottom: Math.Min(vector.y, vector2.y), Top: Math.Max(vector.y, vector2.y));
	}

	private (CM_LobbyScrollItem, PickerSlotSkin?, RouteKey) SlotButton(int slot)
	{
		CM_LobbyScrollItem cM_LobbyScrollItem = Card(_column.transform, "ForgeUI.Slot" + (slot + 1), weaponCard: false);
		GameObject gameObject = cM_LobbyScrollItem.gameObject;
		if (!gameObject.activeSelf)
		{
			gameObject.SetActive(value: true);
		}
		BoxCollider2D boxCollider2D = cM_LobbyScrollItem.m_collider ?? cM_LobbyScrollItem.GetComponent<BoxCollider2D>();
		if (boxCollider2D == null)
		{
			throw new InvalidOperationException("the card prefab has no click box");
		}
		if (!boxCollider2D.enabled)
		{
			Plugin.Error("ui-picker-slot-click-box-was-off", "A picker slot's click box was off when it was made; it was switched on.");
			boxCollider2D.enabled = true;
		}
		Il2CppArrayBase<TextMeshPro> componentsInChildren = gameObject.GetComponentsInChildren<TextMeshPro>(includeInactive: true);
		foreach (TextMeshPro item2 in componentsInChildren)
		{
			NativeUi.SetText(item2, "");
		}
		RouteKey item = Input.Route(cM_LobbyScrollItem, delegate
		{
			Pressed("slot " + (slot + 1));
			Clicked(PickerClick.Slot);
			ChooseSlot(slot);
		}, null);
		_window.AddNonContentItem(cM_LobbyScrollItem);
		return (cM_LobbyScrollItem, PickerSlotSkin.On(cM_LobbyScrollItem, cM_LobbyScrollItem.m_nameText ?? ((componentsInChildren.Length > 0) ? componentsInChildren[0] : null)), item);
	}

	private void LayOutColumn(out float columnLeft)
	{
		SpriteRenderer spriteRenderer = _window.m_background ?? throw new InvalidOperationException("the pop-up window has no background");
		Transform transform = _window.transform;
		(float Left, float Right, float Bottom, float Top) tuple = LocalBounds(spriteRenderer.bounds, transform);
		float item = tuple.Left;
		float item2 = tuple.Bottom;
		float item3 = tuple.Top;
		float num = item3 - item2;
		CM_LobbyScrollItem clothesButton = _bar.m_clothesButton;
		Rect rect = ((clothesButton != null && !clothesButton.WasCollected) ? ItemRect(clothesButton) : new Rect(-225f, -27.5f, 450f, 55f));
		int num2 = Math.Max(1, _slots.Count);
		float num3 = num - 52f - 14f;
		float num4 = Math.Clamp((num3 - (float)(num2 - 1) * 10f) / (float)num2, rect.height, 140f);
		bool flag = (float)num2 * num4 + (float)(num2 - 1) * 10f <= num3;
		float num5 = (flag ? num3 : (num3 - 48f));
		_slotRows = (flag ? num2 : Math.Max(1, (int)((num5 + 10f) / (num4 + 10f))));
		_tile = new Rect(rect.center.x - 165f, rect.center.y - num4 / 2f, 330f, num4);
		float num6 = 358f;
		float num7 = item - 12f;
		float num8 = (columnLeft = num7 - num6);
		_columnBox = Rect.MinMaxRect(num8, item2, num7, item3);
		_tilesTop = item3 - 52f - (flag ? 0f : 24f);
		_upStrip = (flag ? default(Rect) : Rect.MinMaxRect(num8 + 14f, _tilesTop, num7 - 14f, _tilesTop + 24f));
		float num9 = _tilesTop - (float)_slotRows * num4 - (float)(_slotRows - 1) * 10f;
		_downStrip = (flag ? default(Rect) : Rect.MinMaxRect(num8 + 14f, num9 - 24f, num7 - 14f, num9));
		Transform transform2 = ((_window.m_contentContainer != null) ? _window.m_contentContainer.transform : transform);
		float z = transform.InverseTransformPoint(transform2.position).z;
		_column.transform.localRotation = Quaternion.identity;
		_column.transform.localScale = Vector3.one;
		_column.transform.localPosition = new Vector3(0f, 0f, z);
		if (_columnHitArea == null)
		{
			_columnHitArea = HitArea(_column.transform, "ForgeUI.ColumnHitArea", delegate
			{
			}, out _columnRoute);
		}
		_columnHitArea.transform.localPosition = new Vector3((num8 + num7) / 2f, (item2 + item3) / 2f, 1f);
		_columnHitArea.m_collider.size = new Vector2(num6, num);
		if (_columnSkin == null)
		{
			TextMeshPro text = ((_slots.Count > 0) ? _slots[0].Item.GetComponentInChildren<TextMeshPro>(includeInactive: true) : null);
			_columnSkin = new PickerColumnSkin(_decoration.transform, spriteRenderer, text);
			_frame = new PickerFrameSkin(_decoration.transform, spriteRenderer, text);
		}
		foreach (var slot in _slots)
		{
			CM_LobbyScrollItem item4 = slot.Item;
			item4.transform.localRotation = Quaternion.identity;
			item4.transform.localScale = Vector3.one;
			BoxCollider2D boxCollider2D = item4.m_collider ?? item4.GetComponent<BoxCollider2D>();
			if (!(boxCollider2D == null))
			{
				boxCollider2D.offset = _tile.center;
				boxCollider2D.size = new Vector2(_tile.width, _tile.height);
			}
		}
		if ((object)_scrollUp == null)
		{
			_scrollUp = HitArea(_column.transform, "ForgeUI.SlotsUp", delegate
			{
				ScrollSlots(-1);
			}, out _scrollUpRoute);
		}
		if ((object)_scrollDown == null)
		{
			_scrollDown = HitArea(_column.transform, "ForgeUI.SlotsDown", delegate
			{
				ScrollSlots(1);
			}, out _scrollDownRoute);
		}
		NativeUi.SetActive(_scrollUp, !flag);
		NativeUi.SetActive(_scrollDown, !flag);
		if (!flag)
		{
			Place(_scrollUp, _upStrip, 0f);
			Place(_scrollDown, _downStrip, 0f);
		}
		_revealed = -1;
		PlaceSlots();
	}

	private void ScrollSlots(int steps)
	{
		if (!_disposed)
		{
			int num = Math.Clamp(_slotFirst + steps, 0, Math.Max(0, _slots.Count - _slotRows));
			if (num != _slotFirst)
			{
				_slotFirst = num;
				PlaceSlots();
			}
		}
	}

	private void PlaceSlots()
	{
		_slotFirst = Math.Clamp(_slotFirst, 0, Math.Max(0, _slots.Count - _slotRows));
		float x = _columnBox.center.x - _tile.center.x;
		for (int i = 0; i < _slots.Count; i++)
		{
			CM_LobbyScrollItem item = _slots[i].Item;
			if (!(item == null) && !item.WasCollected)
			{
				int num = i - _slotFirst;
				bool flag = num >= 0 && num < _slotRows;
				NativeUi.SetActive(item, flag);
				if (flag)
				{
					float num2 = _tilesTop - (float)num * (_tile.height + 10f) - _tile.height / 2f;
					item.transform.localPosition = new Vector3(x, num2 - _tile.center.y, 0f);
				}
			}
		}
		_columnSkin?.Draw(_columnBox, Source.SlotsHeader, _upStrip, _downStrip, _slotFirst > 0, _slotFirst + _slotRows < _slots.Count);
	}

	private void WheelSlots()
	{
		if (_slotRows >= _slots.Count)
		{
			return;
		}
		float y = UnityEngine.Input.mouseScrollDelta.y;
		if (y == 0f)
		{
			return;
		}
		CM_PageLoadout current = CM_PageLoadout.Current;
		CM_Cursor cM_Cursor = ((current == null) ? null : current.m_cursor);
		if (!(cM_Cursor == null))
		{
			Vector3 vector = _window.transform.InverseTransformPoint(cM_Cursor.transform.position);
			if (_columnBox.Contains(new Vector2(vector.x, vector.y)))
			{
				ScrollSlots((!(y > 0f)) ? 1 : (-1));
			}
		}
	}

	private void RevealSlot()
	{
		if (_slot == _revealed || _slot < 0)
		{
			return;
		}
		_revealed = _slot;
		if (_slot < _slotFirst)
		{
			_slotFirst = _slot;
		}
		else
		{
			if (_slot < _slotFirst + _slotRows)
			{
				return;
			}
			_slotFirst = _slot - _slotRows + 1;
		}
		PlaceSlots();
	}

	private CM_Item HitArea(Transform parent, string name, Action click, out RouteKey route)
	{
		GameObject gameObject = new GameObject(name)
		{
			layer = _column.layer
		};
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		CM_Item cM_Item = gameObject.AddComponent<CM_Item>();
		cM_Item.m_collider = gameObject.AddComponent<BoxCollider2D>();
		cM_Item.Setup();
		cM_Item.m_onBtnPress = new UnityEvent();
		route = Input.Route(cM_Item, click, null);
		cM_Item.ForcePopupLayer();
		_window.AddNonContentItem(cM_Item);
		return cM_Item;
	}

	private static void Place(CM_Item item, Rect box, float z)
	{
		item.transform.localPosition = new Vector3(box.center.x, box.center.y, z);
		item.m_collider.offset = Vector2.zero;
		item.m_collider.size = box.size;
	}

	private static Rect ItemRect(CM_Item item)
	{
		BoxCollider2D boxCollider2D = item.m_collider ?? item.GetComponent<BoxCollider2D>();
		if (boxCollider2D == null)
		{
			return new Rect(-225f, -27.5f, 450f, 55f);
		}
		return new Rect(boxCollider2D.offset - boxCollider2D.size / 2f, boxCollider2D.size);
	}

	private void DrawSlots()
	{
		if (!(_tile.width <= 0f))
		{
			RevealSlot();
			bool numberSlots = Source.NumberSlots;
			for (int i = 0; i < _slots.Count; i++)
			{
				_slots[i].Skin?.Draw(_tile, Source.SlotCard(i, i == _slot), numberSlots ? (i + 1) : 0, i == _slot);
			}
		}
	}

	private void DrawFrame()
	{
		SpriteRenderer background = _window.m_background;
		if (_frame == null || background == null)
		{
			return;
		}
		(float Left, float Right, float Bottom, float Top) tuple = LocalBounds(background.bounds, _window.transform);
		float item = tuple.Left;
		float item2 = tuple.Right;
		float item3 = tuple.Bottom;
		float item4 = tuple.Top;
		string text = ((_tabs.Length == 1) ? _tabs[0] : "");
		Rect rect = Rect.MinMaxRect(item, item4 + 4f, item2 - 64f, item4 + 4f + 50f);
		float num = ListRight();
		float xmax = (float.IsInfinity(num) ? item2 : _window.transform.InverseTransformPoint(new Vector3(num, 0f, 0f)).x);
		Rect edge = Rect.MinMaxRect(item, item3 - 2f, xmax, item3 + 26f);
		Rect box = _frame.Draw(rect, text, Source.Settings != null && text.Length > 0, _settings, edge);
		if (text.Length > 0)
		{
			if ((object)_titleBar == null)
			{
				_titleBar = HitArea(_column.transform, "ForgeUI.TitleBar", delegate
				{
				}, out _barRoute);
			}
			NativeUi.SetActive(_titleBar, active: true);
			Place(_titleBar, rect, 1f);
		}
		else if (_titleBar != null)
		{
			NativeUi.SetActive(_titleBar, active: false);
		}
		if (box.width > 0f)
		{
			if ((object)_gear == null)
			{
				_gear = HitArea(_column.transform, "ForgeUI.Gear", ToggleSettings, out _gearRoute);
			}
			NativeUi.SetActive(_gear, active: true);
			Place(_gear, box, -1f);
		}
		else if (_gear != null)
		{
			NativeUi.SetActive(_gear, active: false);
		}
	}

	private void ToggleSettings()
	{
		if (!_disposed)
		{
			_settings = !_settings;
			_view = new PickerPanelView
			{
				Focus = -1,
				Drag = -1
			};
			_warning = null;
			DrawFrame();
			Info();
		}
	}

	private void Tabs()
	{
		_window.ResetHeaders();
		if (_tabs.Length < 2)
		{
			return;
		}
		for (int i = 0; i < _tabs.Length; i++)
		{
			int index = i;
			_window.AddHeader(RichText.Plain(_tabs[i]), i, (Action<int>)delegate
			{
				SelectTab(index);
			});
		}
	}

	private void SelectTab(int tab)
	{
		if (_disposed)
		{
			return;
		}
		Pressed("tab " + tab);
		try
		{
			if (tab < 0 || tab >= Math.Min(Source.Tabs.Count, 5))
			{
				Refresh();
				return;
			}
			_tab = tab;
			_focus = -1;
			_warning = null;
			Refresh();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-switching-picker-tab-failed", "Switching the picker to tab " + tab + " failed: " + ex);
		}
	}

	private CM_LobbyScrollItem Card(Transform parent, string name, bool weaponCard = true)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(_cardPrefab, parent);
		gameObject.name = name;
		NativeUi.StripLocalization(gameObject);
		CM_LobbyScrollItem cM_LobbyScrollItem = gameObject.GetComponent<CM_LobbyScrollItem>() ?? throw new InvalidOperationException("the card prefab has no CM_LobbyScrollItem");
		CM_InventorySlotItem cM_InventorySlotItem = cM_LobbyScrollItem.TryCast<CM_InventorySlotItem>();
		if (weaponCard && cM_InventorySlotItem != null)
		{
			cM_InventorySlotItem.SetupAsWeaponPicker();
		}
		cM_LobbyScrollItem.m_useInfoPopup = false;
		if (cM_LobbyScrollItem.m_infoPopup != null)
		{
			cM_LobbyScrollItem.m_infoPopup.gameObject.SetActive(value: false);
		}
		cM_LobbyScrollItem.m_onBtnPress = new UnityEvent();
		cM_LobbyScrollItem.ForcePopupLayer();
		return cM_LobbyScrollItem;
	}

	private static Il2CppSystem.Collections.Generic.List<iScrollWindowContent> Content(System.Collections.Generic.IEnumerable<CM_LobbyScrollItem> cards)
	{
		Il2CppSystem.Collections.Generic.List<iScrollWindowContent> list = new Il2CppSystem.Collections.Generic.List<iScrollWindowContent>();
		foreach (CM_LobbyScrollItem card in cards)
		{
			list.Add(new iScrollWindowContent(card.Pointer));
		}
		return list;
	}

	private void BuildEntries(int count, bool hasClear)
	{
		foreach (var (card, _, _, route) in _entryCards)
		{
			Release(card, route);
		}
		_entryCards.Clear();
		if (hasClear)
		{
			AddEntry(-1, "ForgeUI.Clear");
		}
		for (int i = 0; i < count; i++)
		{
			AddEntry(i, "ForgeUI.Entry" + i);
		}
		_entriesTab = _tab;
		_hasClear = hasClear;
		_pitch = 0f;
		_window.SetContentItems(Content(_entryCards.Select<(CM_LobbyScrollItem, int, PickerRowSkin, RouteKey), CM_LobbyScrollItem>(((CM_LobbyScrollItem Card, int Entry, PickerRowSkin Skin, RouteKey Route) e) => e.Card)), 5f);
	}

	private void AddEntry(int entry, string name)
	{
		CM_LobbyScrollItem cM_LobbyScrollItem = Card(_window.transform, name);
		RouteKey item = Input.Route(cM_LobbyScrollItem, delegate
		{
			Pressed("card " + entry);
			Clicked(PickerClick.Entry);
			if (_controls != null)
			{
				Grab(entry);
			}
			else
			{
				Pick(entry);
			}
		}, delegate(bool inside)
		{
			Hover(entry, inside);
		});
		_entryCards.Add((cM_LobbyScrollItem, entry, PickerRowSkin.On(cM_LobbyScrollItem), item));
	}

	private void Hover(int entry, bool inside)
	{
		if (_disposed || _drag >= 0 || (!inside && (!_grid || _focus != entry)) || (inside && _focus == entry))
		{
			return;
		}
		_focus = (inside ? entry : (-1));
		_warning = null;
		try
		{
			DrawRows();
			Info();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picker-source-failed-describe-cards", "Picker source " + Source.GetType().FullName + " failed to describe its cards: " + ex);
		}
	}

	private static void Release(CM_LobbyScrollItem? card, RouteKey route)
	{
		Input.Unroute(route);
		if (!(card == null) && !card.WasCollected)
		{
			card.gameObject.SetActive(value: false);
			Dying.Add(card.gameObject);
		}
	}

	private static void DropDeadItems(CM_ScrollWindow window)
	{
		Il2CppSystem.Collections.Generic.List<iScrollWindowContent> contentItems = window.m_contentItems;
		if (contentItems != null)
		{
			for (int num = contentItems.Count - 1; num >= 0; num--)
			{
				UnityEngine.Object @object = contentItems[num]?.TryCast<UnityEngine.Object>();
				if (@object == null || @object.WasCollected)
				{
					contentItems.RemoveAt(num);
				}
			}
		}
		Il2CppSystem.Collections.Generic.List<CM_Item> nonContentItems = window.m_nonContentItems;
		if (nonContentItems == null)
		{
			return;
		}
		for (int num2 = nonContentItems.Count - 1; num2 >= 0; num2--)
		{
			if (nonContentItems[num2] == null || nonContentItems[num2].WasCollected)
			{
				nonContentItems.RemoveAt(num2);
			}
		}
	}

	private void Pressed(string what)
	{
		_lastPress = what;
		_lastPressFrame = Time.frameCount;
	}

	private void Clicked(PickerClick click)
	{
		if (_disposed)
		{
			return;
		}
		try
		{
			Source.Clicked(click);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picker-source-failed-click", "Picker source " + Source.GetType().FullName + " failed on a " + click.ToString() + " click: " + ex);
		}
	}

	private void ChooseSlot(int slot)
	{
		if (_disposed)
		{
			return;
		}
		if (slot < 0 || slot >= Source.SlotCount)
		{
			Plugin.Error("ui-picker-slot-press-out-of-range", "Picker source " + Source.GetType().FullName + " has fewer slots than the column showed; a slot press was dropped and the column rebuilt.");
			Refresh();
			return;
		}
		if (slot != _slot)
		{
			_view = new PickerPanelView
			{
				Focus = -1,
				Drag = -1
			};
		}
		_slot = slot;
		_focus = -1;
		_warning = null;
		CloseSettings();
		Refresh();
	}

	private void Pick(int entry)
	{
		if (_disposed)
		{
			return;
		}
		string text;
		try
		{
			if (_slot < 0 || _slot >= Source.SlotCount || _tab < 0 || _tab >= Math.Min(Source.Tabs.Count, 5) || entry < -1 || ((entry == -1) ? (Source.ClearCard == null) : (entry >= Source.Entries(_slot, _tab).Count)))
			{
				Refresh();
				return;
			}
			text = Source.Pick(_slot, _tab, entry);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picker-source-failed-pick", "Picker source " + Source.GetType().FullName + " failed to pick: " + ex);
			return;
		}
		_focus = entry;
		_warning = text;
		if (text == null)
		{
			_slot = Source.SlotAfterPick(_slot);
		}
		_view = new PickerPanelView
		{
			Focus = -1,
			Drag = -1
		};
		CloseSettings();
		Refresh();
	}

	private void CloseSettings()
	{
		if (_settings)
		{
			_settings = false;
			DrawFrame();
		}
	}

	private void PanelPress(int i)
	{
		if (_disposed || i < 0 || i >= _hits.Count || _panel == null)
		{
			return;
		}
		PickerHit pickerHit = _hits[i];
		Pressed("panel " + pickerHit.Kind.ToString() + " " + pickerHit.Index);
		try
		{
			switch (pickerHit.Kind)
			{
			case PickerHitKind.Scheme:
				Clicked(PickerClick.Entry);
				_warning = (_settings ? null : Source.PickScheme(_slot, pickerHit.Index));
				_view.Focus = -1;
				Refresh();
				return;
			case PickerHitKind.SchemePage:
				_view.SchemePage += pickerHit.Index;
				break;
			case PickerHitKind.ControlPage:
				_view.ControlPage += pickerHit.Index;
				_view.Focus = -1;
				break;
			case PickerHitKind.Control:
				Clicked(PickerClick.Entry);
				if (pickerHit.Index >= _panel.ControlCount)
				{
					return;
				}
				_view.Focus = pickerHit.Index;
				if (_panel.Control(pickerHit.Index).Drags)
				{
					_view.Drag = pickerHit.Index;
				}
				_dragTrack = pickerHit.Active;
				FollowPanel();
				break;
			}
			Info();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picker-source-failed-pick", "Picker source " + Source.GetType().FullName + " failed to pick: " + ex);
		}
	}

	internal void Refresh()
	{
		if (_disposed)
		{
			return;
		}
		try
		{
			string[] array = Source.Tabs.Take(5).ToArray();
			bool flag = _entriesTab == -2 || !_tabs.SequenceEqual(array);
			if (flag)
			{
				_tabs = array;
				_tab = ((array.Length == 0) ? (-1) : 0);
				_focus = -1;
				_warning = null;
				Tabs();
			}
			int num = Math.Max(0, Source.SlotCount);
			int num2 = ((num == 0) ? (-1) : Math.Clamp(_slot, 0, num - 1));
			if (num2 != _slot)
			{
				_slot = num2;
				_focus = -1;
				_warning = null;
			}
			bool flag2 = _slots.Count != num;
			if (flag2)
			{
				Il2CppSystem.Collections.Generic.List<CM_Item> nonContentItems = _window.m_nonContentItems;
				foreach (var (cM_LobbyScrollItem, _, route) in _slots)
				{
					if (nonContentItems != null && cM_LobbyScrollItem != null && !cM_LobbyScrollItem.WasCollected)
					{
						nonContentItems.Remove(cM_LobbyScrollItem);
					}
					Release(cM_LobbyScrollItem, route);
				}
				_slots.Clear();
				for (int i = 0; i < num; i++)
				{
					_slots.Add(SlotButton(i));
				}
			}
			_controls = ((_tab < 0 || _slot < 0) ? null : Source.Controls(_slot, _tab));
			_grid = _controls == null && Source.Layout == PickerLayout.Grid;
			System.Collections.Generic.IReadOnlyList<PickerCard> readOnlyList;
			if (_tab >= 0 && _controls == null)
			{
				readOnlyList = Source.Entries(_slot, _tab);
			}
			else
			{
				System.Collections.Generic.IReadOnlyList<PickerCard> readOnlyList2 = Array.Empty<PickerCard>();
				readOnlyList = readOnlyList2;
			}
			System.Collections.Generic.IReadOnlyList<PickerCard> readOnlyList3 = readOnlyList;
			PickerCard pickerCard = ((_tab < 0 || _controls != null) ? null : Source.ClearCard);
			int num3 = _controls?.Count ?? readOnlyList3.Count;
			bool flag3 = flag || _entriesTab != _tab || _hasClear != (pickerCard != null) || _entryCards.Count != num3 + ((pickerCard != null) ? 1 : 0);
			if (flag3)
			{
				_focus = -1;
				_drag = -1;
				BuildEntries(num3, pickerCard != null);
			}
			if (_slot < 0 || _tab < 0 || _focus < -1 || _focus >= num3)
			{
				_focus = -1;
			}
			if (_drag >= num3)
			{
				_drag = -1;
			}
			string slotsHeader = Source.SlotsHeader;
			if (!_opening && (flag2 || _slotsHeader != slotsHeader))
			{
				_window.transform.localScale = _windowScale;
				_window.transform.localPosition = new Vector3(0f, 350f, _windowPosition.z);
				LayOutColumn(out var columnLeft);
				Fit(columnLeft);
				PickerSkin.Clip(_window);
			}
			_slotsHeader = slotsHeader;
			if (!_opening)
			{
				DrawSlots();
			}
			if (_controls != null)
			{
				DrawRows();
			}
			else
			{
				DrawRows(readOnlyList3, pickerCard);
			}
			if (flag || flag3 || flag2)
			{
				if (_tab >= 0 && _tabs.Length > 1)
				{
					_window.SelectHeader(_tab);
				}
				_window.UpdatePopupChildItems();
				SettleLayout();
				if (_grid && _controls == null)
				{
					Grid();
					DrawRows(readOnlyList3, pickerCard);
				}
			}
			_tabSkin.Draw(_window, (_tabs.Length > 1) ? ((System.Collections.Generic.IReadOnlyList<string>)_tabs) : ((System.Collections.Generic.IReadOnlyList<string>)Array.Empty<string>()), _tab);
			if (!_opening)
			{
				DrawFrame();
			}
			Info();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-picker-source-failed-describe-cards", "Picker source " + Source.GetType().FullName + " failed to describe its cards: " + ex);
		}
	}

	private void DrawRows()
	{
		if (_controls == null)
		{
			System.Collections.Generic.IReadOnlyList<PickerCard> entries;
			if (_tab >= 0)
			{
				entries = Source.Entries(_slot, _tab);
			}
			else
			{
				System.Collections.Generic.IReadOnlyList<PickerCard> readOnlyList = Array.Empty<PickerCard>();
				entries = readOnlyList;
			}
			DrawRows(entries, (_tab < 0) ? null : Source.ClearCard);
		}
		else
		{
			_listRight = ListRight();
			DrawControls();
		}
	}

	private void DrawControls()
	{
		bool flag = false;
		float listRight = _listRight;
		foreach (var entryCard in _entryCards)
		{
			int item = entryCard.Entry;
			PickerRowSkin item2 = entryCard.Skin;
			if (item2 != null && item >= 0 && item < _controls.Count)
			{
				item2.DrawControl(_controls[item], item == _focus, item == _drag, listRight);
				flag |= item2.Grew;
			}
		}
		if (flag)
		{
			PickerSkin.Clip(_window);
		}
	}

	private void DrawRows(System.Collections.Generic.IReadOnlyList<PickerCard> entries, PickerCard? clear)
	{
		bool flag = false;
		float listRight = ListRight();
		foreach (var entryCard in _entryCards)
		{
			int item = entryCard.Entry;
			PickerRowSkin item2 = entryCard.Skin;
			if (item2 == null)
			{
				continue;
			}
			PickerCard pickerCard = ((item < 0) ? clear : ((item < entries.Count) ? entries[item] : null));
			if (pickerCard != null)
			{
				if (_grid)
				{
					item2.DrawCard(pickerCard, item == _focus);
				}
				else
				{
					item2.Draw(pickerCard, item == _focus, listRight);
				}
				flag |= item2.Grew;
			}
		}
		if (flag)
		{
			PickerSkin.Clip(_window);
		}
	}

	private void Grid()
	{
		if (_entryCards.Count == 0)
		{
			return;
		}
		Transform transform = _entryCards[0].Card.transform;
		if (_pitch <= 0f)
		{
			_rowBox = PickerSkin.Box(_entryCards[0].Card, new Rect(-400f, -60f, 800f, 120f));
			_pitch = ((_entryCards.Count > 1) ? Math.Abs(transform.InverseTransformPoint(_entryCards[1].Card.transform.position).y) : 0f);
			if (_pitch < _rowBox.height)
			{
				_pitch = _rowBox.height * 1.08f;
			}
			_cellSpan = ((_entryCards.Count > 1) ? (_entryCards[1].Card.PosYStartEnd.y - _entryCards[0].Card.PosYStartEnd.x) : 0f);
		}
		float num = ListRight();
		float num2 = (float.IsInfinity(num) ? _rowBox.xMax : Math.Min(_rowBox.xMax, transform.InverseTransformPoint(new Vector3(num, transform.position.y, transform.position.z)).x));
		float xMin = _rowBox.xMin;
		float yMax = _rowBox.yMax;
		float ymin = yMax - (_pitch + _rowBox.height);
		float num3 = (xMin + num2) / 2f;
		Rect box = Rect.MinMaxRect(xMin, ymin, num3 - 7f, yMax);
		Rect box2 = Rect.MinMaxRect(num3 + 7f, ymin, num2, yMax);
		for (int i = 0; i < _entryCards.Count; i += 2)
		{
			CM_LobbyScrollItem item = _entryCards[i].Card;
			SetBox(item, box);
			Vector2 posYStartEnd = (item.PosYStartEnd = Cell(item));
			if (i + 1 >= _entryCards.Count)
			{
				break;
			}
			CM_LobbyScrollItem item2 = _entryCards[i + 1].Card;
			item2.transform.position = item.transform.position;
			SetBox(item2, box2);
			item2.PosYStartEnd = posYStartEnd;
		}
		_window.UpdateContentItemVisibility();
	}

	private Vector2 Cell(CM_LobbyScrollItem left)
	{
		float x = left.PosYStartEnd.x;
		if (_cellSpan != 0f)
		{
			return new Vector2(x, x + _cellSpan);
		}
		return left.PosYStartEnd;
	}

	private static void SetBox(Component item, Rect box)
	{
		BoxCollider2D boxCollider2D = item.GetComponent<BoxCollider2D>() ?? item.GetComponentInChildren<BoxCollider2D>(includeInactive: true);
		if (!(boxCollider2D == null))
		{
			Transform transform = boxCollider2D.transform;
			Vector3 vector = transform.InverseTransformPoint(item.transform.TransformPoint(new Vector3(box.xMin, box.yMin, 0f)));
			Vector3 vector2 = transform.InverseTransformPoint(item.transform.TransformPoint(new Vector3(box.xMax, box.yMax, 0f)));
			boxCollider2D.offset = new Vector2((vector.x + vector2.x) / 2f, (vector.y + vector2.y) / 2f);
			boxCollider2D.size = new Vector2(Math.Abs(vector2.x - vector.x), Math.Abs(vector2.y - vector.y));
		}
	}

	private float ListRight()
	{
		BoxCollider2D boxCollider2D = _window.InfoBox?.m_collider;
		if (boxCollider2D == null || boxCollider2D.WasCollected)
		{
			return float.PositiveInfinity;
		}
		return boxCollider2D.transform.TransformPoint(new Vector3(boxCollider2D.offset.x - boxCollider2D.size.x / 2f, boxCollider2D.offset.y, 0f)).x - 30f * _window.transform.lossyScale.x;
	}

	private void Info()
	{
		CM_ScrollWindowInfoBox infoBox = _window.InfoBox;
		if (infoBox == null)
		{
			return;
		}
		if (_detail == null || _detailBox != infoBox.Pointer)
		{
			_detail?.Destroy();
			infoBox.SetInfoBox("", "", "", "", "", null);
			if (infoBox.m_infoMainIcon != null)
			{
				infoBox.m_infoMainIcon.enabled = false;
			}
			_detail = PickerDetailSkin.On(infoBox);
			_detailBox = infoBox.Pointer;
		}
		if (_settings)
		{
			System.Collections.Generic.IReadOnlyList<UIControl> settings = Source.Settings;
			if (settings != null)
			{
				_info = Source.SettingsInfo;
				_panel = new PickerPanel
				{
					Controls = settings,
					RowScale = 1.6f
				};
				goto IL_014c;
			}
		}
		_info = ((_slot < 0 || _tab < 0) ? new PickerInfo() : Source.Info(_slot, _tab, _focus));
		_panel = ((_slot < 0) ? null : Source.Panel(_slot, (_tab < 0) ? (-1) : _focus));
		goto IL_014c;
		IL_014c:
		if (_panel == null)
		{
			_detail?.Draw(_info, _warning);
			_hits.Clear();
		}
		else
		{
			_detail?.Draw(_info, _warning, _panel, _view, _hits);
		}
		_detailSpace = infoBox.transform;
		PlaceHits(_detailSpace);
	}

	private void RedrawPanel()
	{
		if (_panel != null)
		{
			_detail?.DrawControls(_panel, _view);
		}
	}

	private void PlaceHits(Transform box)
	{
		Transform transform = _column.transform;
		float z = transform.InverseTransformPoint(box.position).z - 1f;
		for (int i = 0; i < _hits.Count; i++)
		{
			if (i == _hitAreas.Count)
			{
				int index = i;
				RouteKey route;
				CM_Item item = HitArea(transform, "ForgeUI.PanelHit" + i, delegate
				{
					PanelPress(index);
				}, out route);
				_hitAreas.Add((item, route));
			}
			CM_Item item2 = _hitAreas[i].Item;
			if (!(item2 == null) && !item2.WasCollected)
			{
				Rect box2 = _hits[i].Box;
				Vector3 vector = transform.InverseTransformPoint(box.TransformPoint(new Vector3(box2.xMin, box2.yMin, 0f)));
				Vector3 vector2 = transform.InverseTransformPoint(box.TransformPoint(new Vector3(box2.xMax, box2.yMax, 0f)));
				NativeUi.SetActive(item2, active: true);
				Place(item2, Rect.MinMaxRect(Math.Min(vector.x, vector2.x), Math.Min(vector.y, vector2.y), Math.Max(vector.x, vector2.x), Math.Max(vector.y, vector2.y)), z);
			}
		}
		for (int j = _hits.Count; j < _hitAreas.Count; j++)
		{
			CM_Item item3 = _hitAreas[j].Item;
			if ((object)item3 != null && !item3.WasCollected)
			{
				NativeUi.SetActive(item3, active: false);
			}
		}
	}

	private void TakeDown(bool closing, string via)
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		Plugin.Notice("ui-picker-closed " + Source.GetType().FullName + ": via " + via + " at frame " + Time.frameCount + ", last press " + ((_lastPressFrame < 0) ? "none" : (_lastPress + " at frame " + _lastPressFrame)));
		if (Current == this)
		{
			Current = null;
		}
		_lastClosed = Source;
		_closedFrame = Time.frameCount;
		try
		{
			if (_window != null && !_window.WasCollected)
			{
				if (closing)
				{
					_window.SetVisible(visible: false);
				}
				_window.m_contentItems = new Il2CppSystem.Collections.Generic.List<iScrollWindowContent>();
				Il2CppSystem.Collections.Generic.List<CM_Item> nonContentItems = _window.m_nonContentItems;
				if (nonContentItems != null)
				{
					foreach (var slot in _slots)
					{
						CM_LobbyScrollItem item = slot.Item;
						if (item != null && !item.WasCollected)
						{
							nonContentItems.Remove(item);
						}
					}
					if (_columnHitArea != null && !_columnHitArea.WasCollected)
					{
						nonContentItems.Remove(_columnHitArea);
					}
					if (_scrollUp != null && !_scrollUp.WasCollected)
					{
						nonContentItems.Remove(_scrollUp);
					}
					if (_scrollDown != null && !_scrollDown.WasCollected)
					{
						nonContentItems.Remove(_scrollDown);
					}
					foreach (var hitArea in _hitAreas)
					{
						CM_Item item2 = hitArea.Item;
						if (item2 != null && !item2.WasCollected)
						{
							nonContentItems.Remove(item2);
						}
					}
					if (_gear != null && !_gear.WasCollected)
					{
						nonContentItems.Remove(_gear);
					}
					if (_titleBar != null && !_titleBar.WasCollected)
					{
						nonContentItems.Remove(_titleBar);
					}
				}
				if (_window.InfoBox?.m_infoMainIcon != null)
				{
					_window.InfoBox.m_infoMainIcon.enabled = true;
				}
				_window.transform.localScale = _windowScale;
				_window.transform.localPosition = _windowPosition;
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-emptying-pop-up-lists-after-picker", "Emptying the pop-up lists after the picker failed: " + ex);
		}
		try
		{
			_tabSkin.Destroy();
			foreach (var (transform, localPosition) in _lifted)
			{
				if (transform != null && !transform.WasCollected)
				{
					transform.localPosition = localPosition;
				}
			}
			_lifted.Clear();
			_detail?.Destroy();
			_detail = null;
			_frame?.Destroy();
			_frame = null;
		}
		catch (Exception ex2)
		{
			Plugin.Error("ui-removing-pickers-tabs-details-failed", "Removing the picker's tabs and details failed: " + ex2);
		}
		foreach (var (card, _, route) in _slots)
		{
			Release(card, route);
		}
		foreach (var (card2, _, _, route2) in _entryCards)
		{
			Release(card2, route2);
		}
		_slots.Clear();
		_entryCards.Clear();
		Input.Unroute(_columnRoute);
		Input.Unroute(_scrollUpRoute);
		Input.Unroute(_scrollDownRoute);
		Input.Unroute(_gearRoute);
		Input.Unroute(_barRoute);
		foreach (var hitArea2 in _hitAreas)
		{
			Input.Unroute(hitArea2.Route);
		}
		_hitAreas.Clear();
		if (_column != null && !_column.WasCollected)
		{
			_column.SetActive(value: false);
			Dying.Add(_column);
		}
		try
		{
			if (closing && _window != null && !_window.WasCollected)
			{
				_window.ClearContent();
			}
		}
		catch (Exception ex3)
		{
			Plugin.Error("ui-clearing-pop-up-after-picker-failed", "Clearing the pop-up after the picker failed: " + ex3);
		}
		try
		{
			Source.Closed();
		}
		catch (Exception ex4)
		{
			Plugin.Error("ui-picker-source-failed-closing", "Picker source " + Source.GetType().FullName + " failed on closing: " + ex4);
		}
		_sweep = true;
	}
}
