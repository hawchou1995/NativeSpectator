using System;
using System.Collections.Generic;
using ForgeCore;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class ChatDock
{
	internal struct LineBar
	{
		internal float Bottom;

		internal float Top;

		internal TextMeshPro Text;

		internal Color Colour;
	}

	private static readonly string ElementId = ModIds.Join("HawChow.NativeSpectator.Core", "ChatFocus");

	private const float Recheck = 0.1f;

	private static ChatPlate? _plate;

	private static PUI_GameEventLog? _log;

	private static RectTransform? _rect;

	private static Camera? _camera;

	private static Vector3 _home;

	private static bool _moved;

	private static GameChatMove? _owner;

	private static float _line = 20f;

	private static float _row = 25f;

	private static float _gameLine = 20f;

	private static int _measuredWidth;

	private static int _measuredHeight;

	private static int _count = -1;

	private static int _skinCount = -1;

	private static float _nextCheck;

	private static float _nextSkin;

	private static float _top;

	private const float SkinRecheck = 0.25f;

	private static readonly System.Collections.Generic.Dictionary<IntPtr, Renderer> Overflow = new System.Collections.Generic.Dictionary<IntPtr, Renderer>();

	internal static readonly System.Collections.Generic.List<LineBar> Bars = new System.Collections.Generic.List<LineBar>();

	private static readonly System.Collections.Generic.List<IntPtr> Back = new System.Collections.Generic.List<IntPtr>();

	private static bool _subscribed;

	private static bool _typing;

	private static bool _idle;

	private static bool _failed;

	private static bool _missingLogged;

	private static float _alpha;

	private static float _last;

	private static float _lastLine;

	internal static float Stripe { get; private set; }

	internal static float Alpha => _alpha;

	internal static HudBox? Plate { get; private set; }

	internal static float Band => _row;

	internal static Color Accent { get; private set; } = UIKitColors.Cockpit;

	internal static HudBox? Idle { get; private set; }

	internal static float IdleAlpha { get; private set; } = 1f;

	internal static void Update(GameChatMove? owner)
	{
		Subscribe();
		PUI_GameEventLog pUI_GameEventLog = GuiManager.PlayerLayer?.m_gameEventLog;
		if (pUI_GameEventLog != null && pUI_GameEventLog.WasCollected)
		{
			pUI_GameEventLog = null;
		}
		bool num;
		if (!(pUI_GameEventLog == null))
		{
			if (_log == null || _log.WasCollected)
			{
				goto IL_0073;
			}
			num = _log.Pointer != pUI_GameEventLog.Pointer;
		}
		else
		{
			num = _log != null;
		}
		if (num)
		{
			goto IL_0073;
		}
		goto IL_0079;
		IL_0073:
		Attach(pUI_GameEventLog);
		goto IL_0079;
		IL_0079:
		if (owner != _owner)
		{
			PutBack();
			_owner = owner;
		}
		if (_rect == null || _log == null)
		{
			Focus(null, docked: false);
			return;
		}
		if (Frame.ScreenWidth != _measuredWidth || Frame.ScreenHeight != _measuredHeight)
		{
			Measure();
		}
		HudBox? hudBox = null;
		Idle = null;
		bool docked = false;
		ChatLook chatLook = owner?.Look;
		Stripe = ((chatLook != null && chatLook.Stripe > 0f) ? chatLook.Stripe : 0f);
		if (Stripe <= 0f)
		{
			Bars.Clear();
		}
		if (owner != null)
		{
			HudElement hudElement = owner.Space.HudElement;
			if (hudElement != null && hudElement.State == LayoutState.Placed)
			{
				Size(owner);
				HudBox box = hudElement.Box;
				Place(box);
				float unscaledTime = Frame.UnscaledTime;
				int num2 = _log.m_logItems?.Count ?? 0;
				ChatLook look = owner.Look;
				bool flag = _typing || _alpha > 0f;
				bool flag2 = look != null && !flag;
				if (flag || flag2 != _idle || num2 != _count || unscaledTime >= _nextCheck)
				{
					_nextCheck = unscaledTime + 0.1f;
					_count = num2;
					_idle = flag2;
					_top = Lines(flag2 ? ChatDockMath.IdleCeiling(box, _row, _line, look.IdleLines) : ChatDockMath.Ceiling(box));
				}
				hudBox = ChatDockMath.Plate(box, _top, _row);
				Accent = owner.Accent;
				docked = true;
				if (look != null)
				{
					if (num2 != _skinCount || unscaledTime >= _nextSkin || !ChatSkin.On)
					{
						_nextSkin = unscaledTime + 0.25f;
						_skinCount = num2;
						ChatSkin.Apply(_log, look, (_line > 0f) ? (_gameLine / _line) : 0f, box.Right - 10f);
					}
					float num4 = (IdleAlpha = ChatSkin.Fade(flag2 ? ChatDockMath.IdleAlpha(unscaledTime - _lastLine, look.IdleSeconds, look.IdleOpacity) : 1f));
					if (flag2 && num4 > 0.01f && _top > ChatDockMath.Corner(box).Y + _row + 1f)
					{
						Idle = hudBox;
					}
				}
				else
				{
					ChatSkin.Restore();
				}
				goto IL_0338;
			}
		}
		ShowOverflow();
		ChatSkin.Restore();
		Accent = UIKitColors.Cockpit;
		goto IL_0338;
		IL_0338:
		Focus(hudBox, docked);
	}

	private static void Subscribe()
	{
		if (!_subscribed)
		{
			_subscribed = true;
			GameHooks.GameLogAdded.After(delegate
			{
				_lastLine = Frame.UnscaledTime;
			});
		}
	}

	internal static void Reset()
	{
		PutBack();
		_owner = null;
		_log = null;
		_rect = null;
	}

	private static void Attach(PUI_GameEventLog? log)
	{
		PutBack();
		_log = log;
		_rect = log?.transform.TryCast<RectTransform>();
		_camera = ((log == null) ? null : NativeUi.CameraFor(log.transform));
		_home = ((_rect != null) ? _rect.localPosition : default(Vector3));
		_measuredWidth = (_measuredHeight = 0);
		if (log != null && _rect == null && !_missingLogged)
		{
			_missingLogged = true;
			Plugin.Error("ui-games-chat-box-has-no-rect", "The game's chat box has no rect: it is neither docked nor lit.");
		}
	}

	private static void PutBack()
	{
		ShowOverflow();
		ChatSkin.Restore();
		_count = (_skinCount = -1);
		if (_moved)
		{
			_moved = false;
			if (_rect != null && !_rect.WasCollected)
			{
				_rect.localPosition = _home;
			}
		}
	}

	internal static bool ToHud(Vector3 world, out float x, out float y)
	{
		float vx;
		float vy;
		if (_camera != null && !_camera.WasCollected)
		{
			Vector3 vector = _camera.WorldToViewportPoint(world);
			if (vector.z <= 0f)
			{
				x = (y = 0f);
				return false;
			}
			vx = vector.x;
			vy = vector.y;
		}
		else
		{
			vx = world.x / (float)Frame.ScreenWidth;
			vy = world.y / (float)Frame.ScreenHeight;
		}
		return HudScreen.FromViewport(vx, vy, out x, out y);
	}

	private static void Measure()
	{
		if (_rect == null || _log == null)
		{
			return;
		}
		Rect rect = _rect.rect;
		_gameLine = ((_log.m_logItemHeight > 0f) ? _log.m_logItemHeight : 20f);
		if (ToHud(_rect.TransformPoint(new Vector3(rect.XMin(), rect.YMin(), 0f)), out var x, out var y) && ToHud(_rect.TransformPoint(new Vector3(rect.XMin(), rect.YMin() + _gameLine, 0f)), out x, out var y2))
		{
			float num = y2 - y;
			float num2 = 25f * num / _gameLine;
			Transform itemAlign = _log.m_itemAlign;
			if (itemAlign != null && !itemAlign.WasCollected && ToHud(itemAlign.position, out x, out var y3) && y3 - y > 1f)
			{
				num2 = y3 - y;
			}
			if (num > 1f && num < 200f)
			{
				_line = num;
			}
			if (num2 > 1f && num2 < 400f)
			{
				_row = num2;
			}
			_measuredWidth = Frame.ScreenWidth;
			_measuredHeight = Frame.ScreenHeight;
		}
	}

	private static void Size(GameChatMove owner)
	{
		HudElement hudElement = owner.Space.HudElement;
		float num = ChatDockMath.SlotHeight(owner.Lines, _line, _row);
		HudSlot slot = hudElement.Slot;
		if (Math.Abs(slot.Height - num) > 0.5f || Math.Abs(slot.Width - owner.Width) > 0.5f)
		{
			hudElement.Resize(owner.Width, num);
		}
	}

	private static void Place(HudBox slot)
	{
		if (_rect == null)
		{
			return;
		}
		var (num, num2) = ChatDockMath.Corner(slot);
		if (HudScreen.ToViewport(new HudBox(num, num2, num, num2), out var low, out var _))
		{
			Rect rect = _rect.rect;
			Vector2 vector = new Vector2(low.x * (float)Frame.ScreenWidth, low.y * (float)Frame.ScreenHeight);
			Vector3 vector2 = _rect.TransformPoint(new Vector3(rect.XMin(), rect.YMin(), 0f));
			Camera camera = ((_camera != null && !_camera.WasCollected) ? _camera : null);
			Vector3 vector3 = ((camera != null) ? camera.WorldToScreenPoint(vector2) : vector2);
			_moved = true;
			if (!(Math.Abs(vector3.x - vector.x) < 0.5f) || !(Math.Abs(vector3.y - vector.y) < 0.5f))
			{
				Vector3 vector4 = ((camera != null) ? camera.ScreenToWorldPoint(new Vector3(vector.x, vector.y, vector3.z)) : new Vector3(vector.x, vector.y, vector2.z));
				_rect.position += vector4 - vector2;
			}
		}
	}

	private static float Lines(float ceiling)
	{
		float num = float.MinValue;
		Bars.Clear();
		Il2CppSystem.Collections.Generic.List<PUI_GameEventLog_Item> list = _log?.m_logItems;
		float x;
		if (list != null)
		{
			for (int i = 0; i < list.Count; i++)
			{
				PUI_GameEventLog_Item pUI_GameEventLog_Item = list[i];
				if (pUI_GameEventLog_Item == null || pUI_GameEventLog_Item.WasCollected || !pUI_GameEventLog_Item.gameObject.activeInHierarchy || !ToHud(pUI_GameEventLog_Item.transform.TransformPoint(new Vector3(0f, _gameLine, 0f)), out x, out var y))
				{
					continue;
				}
				bool flag = ChatDockMath.Overflows(ceiling, y);
				TextMeshPro text = pUI_GameEventLog_Item.m_text;
				Renderer renderer = ((text != null && !text.WasCollected) ? text.renderer : null);
				if (renderer != null)
				{
					IntPtr pointer = renderer.Pointer;
					if (flag)
					{
						if (renderer.enabled)
						{
							renderer.enabled = false;
						}
						Overflow[pointer] = renderer;
					}
					else if (Overflow.Remove(pointer))
					{
						renderer.enabled = true;
					}
				}
				if (!flag && y > num)
				{
					num = y;
				}
				if (!flag && Stripe > 0f && renderer != null && ToHud(pUI_GameEventLog_Item.transform.position, out x, out var y2))
				{
					Bars.Add(new LineBar
					{
						Bottom = y2,
						Top = y,
						Text = text,
						Colour = ChatSkin.SenderOf(pUI_GameEventLog_Item)
					});
				}
			}
		}
		Back.Clear();
		foreach (System.Collections.Generic.KeyValuePair<IntPtr, Renderer> item in Overflow)
		{
			if (item.Value == null || item.Value.WasCollected)
			{
				Back.Add(item.Key);
			}
		}
		foreach (IntPtr item2 in Back)
		{
			Overflow.Remove(item2);
		}
		if (num > float.MinValue)
		{
			return num;
		}
		if (!(_rect != null) || !ToHud(_rect.TransformPoint(new Vector3(_rect.rect.xMin, _rect.rect.yMin, 0f)), out x, out var y3))
		{
			return 0f;
		}
		return y3;
	}

	private static void ShowOverflow()
	{
		foreach (Renderer value in Overflow.Values)
		{
			if (value != null && !value.WasCollected)
			{
				value.enabled = true;
			}
		}
		Overflow.Clear();
	}

	private static void Focus(HudBox? moved, bool docked)
	{
		if (_failed)
		{
			return;
		}
		bool flag = GameEventSources.InLevel && !HudFocus.Away && PlayerChatManager.InChatMode;
		float unscaledTime = Frame.UnscaledTime;
		float dt = ((_last > 0f) ? (unscaledTime - _last) : 0f);
		_last = unscaledTime;
		if (flag != _typing)
		{
			_typing = flag;
			if (!flag)
			{
				_lastLine = unscaledTime;
			}
		}
		_alpha = ChatDockMath.Fade(_alpha, flag, dt);
		bool flag2 = _alpha > 0f || flag;
		if (!flag2 && !Idle.HasValue)
		{
			Plate = null;
			if (_plate != null && _plate.Visible)
			{
				_plate.Visible = false;
			}
			return;
		}
		if (flag)
		{
			KeepHudParentsOn();
		}
		Plate = ((docked && flag2) ? moved : null);
		if (_plate == null)
		{
			_plate = Hud.Add(ElementId, new ChatPlate(), new HudSlot(HudRegion.World));
			if (_plate == null)
			{
				_failed = true;
				return;
			}
		}
		bool flag3 = Plate.HasValue || Idle.HasValue;
		if (_plate.Visible != flag3)
		{
			_plate.Visible = flag3;
		}
	}

	private static void KeepHudParentsOn()
	{
		PUI_Inventory list = Hud.List;
		if (list == null || list.WasCollected)
		{
			return;
		}
		Transform transform = list.transform;
		while (transform != null && !transform.WasCollected)
		{
			GameObject gameObject = transform.gameObject;
			if (!gameObject.activeSelf)
			{
				gameObject.SetActive(value: true);
			}
			transform = transform.parent;
		}
	}
}
