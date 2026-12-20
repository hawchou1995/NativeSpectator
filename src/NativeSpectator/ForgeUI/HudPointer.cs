using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public static class HudPointer
{
	public enum ButtonSoundKind
	{
		Hover,
		Click,
		Denied
	}

	private sealed class PointerView : HudWidget
	{
		private HudCanvas? _canvas;

		internal override void Build(HudElement hud)
		{
			_canvas = new HudCanvas(hud);
		}

		internal override void Tick(HudElement hud, float now, float dt)
		{
			if (_canvas != null && _canvas.Begin())
			{
				if (Position(hud, out var x, out var y))
				{
					Sprite sprite = UIKitSprites.Arrow(ArrowDirection.Up);
					_canvas.Sprite(sprite, x + 6f, y - 10f, 24f, 28f, UIKitColors.Shade, 25f);
					_canvas.Sprite(sprite, x + 6f, y - 10f, 17f, 21f, UIKitColors.Bright, 25f);
				}
				_canvas.End();
			}
		}
	}

	private static readonly List<PointerHold> Holds = new List<PointerHold>();

	private static readonly List<PointerToggle> Toggles = new List<PointerToggle>();

	private static InputLease? _lease;

	private static bool _shown;

	private static bool _placed;

	private static float _x;

	private static float _y;

	private static PointerView? _view;

	private static Vector3 _mouse;

	private static bool _freed;

	private static readonly InputAction[] Blocked = new InputAction[23]
	{
		InputAction.LookHorizontal,
		InputAction.LookVertical,
		InputAction.Fire,
		InputAction.Aim,
		InputAction.Reload,
		InputAction.Use,
		InputAction.Melee,
		InputAction.MoveHorizontal,
		InputAction.MoveVertical,
		InputAction.Jump,
		InputAction.Run,
		InputAction.Crouch,
		InputAction.ScrollItems,
		InputAction.SelectStandard,
		InputAction.SelectSpecial,
		InputAction.SelectMelee,
		InputAction.SelectTool,
		InputAction.SelectConsumable,
		InputAction.SelectResourcePack,
		InputAction.SelectHackingTool,
		InputAction.Flashlight,
		InputAction.NavMarkerPing,
		InputAction.UseOnAlly
	};

	private static readonly List<(float Left, float Bottom, float Right, float Top)> CoversNow = new List<(float, float, float, float)>();

	private static readonly List<(float Left, float Bottom, float Right, float Top)> CoversBefore = new List<(float, float, float, float)>();

	private static int _inPopup;

	private static float _downX;

	private static float _downY;

	private static bool _pressing;

	private static int _hoverNow;

	private static int _hoverBefore;

	private static ConfigEntry<float>? _speed;

	public static bool Shown => _shown;

	public static bool Pressed
	{
		get
		{
			if (_shown)
			{
				return UnityEngine.Input.GetMouseButtonDown(0);
			}
			return false;
		}
	}

	public static bool Held
	{
		get
		{
			if (_shown)
			{
				return UnityEngine.Input.GetMouseButton(0);
			}
			return false;
		}
	}

	public static bool Released
	{
		get
		{
			if (_shown)
			{
				return UnityEngine.Input.GetMouseButtonUp(0);
			}
			return false;
		}
	}

	public static Action<ButtonSoundKind>? ButtonSound { get; set; }

	internal static float Speed => (_speed ?? (_speed = Settings.Bind("HawChow.NativeSpectator.Core", "Hud", "PointerScale", 1f, "How fast the HUD pointer and the wheel's pointer move compared with the mouse: 1 moves it by the same share of the screen as the mouse's own movement (the same as the system cursor); 2 is twice as fast."))).Value;

	public static PointerHold Hold(string modId)
	{
		PointerHold pointerHold = new PointerHold(modId ?? throw new ArgumentNullException("modId"));
		Holds.Add(pointerHold);
		return pointerHold;
	}

	public static PointerToggle Toggle(string modId)
	{
		PointerToggle pointerToggle = new PointerToggle(Hold(modId));
		Toggles.Add(pointerToggle);
		return pointerToggle;
	}

	internal static void Release(PointerHold hold)
	{
		Holds.Remove(hold);
	}

	internal static void Release(PointerToggle toggle)
	{
		Toggles.Remove(toggle);
	}

	internal static bool Draws(HudElement element)
	{
		if (_view != null)
		{
			return _view.Element == element;
		}
		return false;
	}

	public static bool Position(HudElement hud, out float x, out float y)
	{
		x = (y = 0f);
		if (!_shown || hud == null)
		{
			return false;
		}
		x = _x - hud.Entry.RootX;
		y = _y - hud.Entry.RootY;
		return true;
	}

	public static bool ScreenBounds(HudElement hud, out float left, out float bottom, out float right, out float top)
	{
		left = (bottom = (right = (top = 0f)));
		if (hud == null || !Edges(out left, out bottom, out right, out top))
		{
			return false;
		}
		left -= hud.Entry.RootX;
		right -= hud.Entry.RootX;
		bottom -= hud.Entry.RootY;
		top -= hud.Entry.RootY;
		return true;
	}

	private static bool Edges(out float left, out float bottom, out float right, out float top)
	{
		right = (top = 0f);
		if (HudScreen.FromViewport(0f, 0f, out left, out bottom) && HudScreen.FromViewport(1f, 1f, out right, out top) && right > left)
		{
			return top > bottom;
		}
		return false;
	}

	public static bool Over(HudElement hud, float x, float y, float width, float height)
	{
		if (Position(hud, out var x2, out var y2) && Math.Abs(x2 - x) <= width / 2f && Math.Abs(y2 - y) <= height / 2f)
		{
			return !Covered();
		}
		return false;
	}

	public static PopupScope Popup(HudElement hud, float x, float y, float width, float height)
	{
		if (hud != null)
		{
			float num = x + hud.Entry.RootX;
			float num2 = y + hud.Entry.RootY;
			CoversNow.Add((num - width / 2f, num2 - height / 2f, num + width / 2f, num2 + height / 2f));
		}
		_inPopup++;
		return new PopupScope(open: true);
	}

	internal static void LeavePopup()
	{
		if (_inPopup > 0)
		{
			_inPopup--;
		}
	}

	private static bool Covered()
	{
		if (_inPopup > 0)
		{
			return false;
		}
		if (!On(CoversNow))
		{
			return On(CoversBefore);
		}
		return true;
		static bool On(List<(float Left, float Bottom, float Right, float Top)> covers)
		{
			foreach (var cover in covers)
			{
				if (_x >= cover.Left && _x <= cover.Right && _y >= cover.Bottom && _y <= cover.Top)
				{
					return true;
				}
			}
			return false;
		}
	}

	private static bool Within(float px, float py, HudElement hud, float x, float y, float width, float height)
	{
		if (Math.Abs(px - hud.Entry.RootX - x) <= width / 2f)
		{
			return Math.Abs(py - hud.Entry.RootY - y) <= height / 2f;
		}
		return false;
	}

	public static bool Clicked(HudElement hud, float x, float y, float width, float height)
	{
		if (Released && _pressing && hud != null && Within(_downX, _downY, hud, x, y, width, height))
		{
			return Over(hud, x, y, width, height);
		}
		return false;
	}

	public static bool PressedOn(HudElement hud, float x, float y, float width, float height)
	{
		if (Held && _pressing && hud != null && Within(_downX, _downY, hud, x, y, width, height))
		{
			return !Covered();
		}
		return false;
	}

	public static bool Hover(HudElement hud, float x, float y, float width, float height)
	{
		if (!Over(hud, x, y, width, height))
		{
			return false;
		}
		int num = (_hoverNow = HashCode.Combine(hud, (int)MathF.Round(x), (int)MathF.Round(y), (int)MathF.Round(width)));
		if (_hoverBefore != num)
		{
			ButtonSound?.Invoke(ButtonSoundKind.Hover);
		}
		return true;
	}

	public static bool Click(HudElement hud, float x, float y, float width, float height, bool enabled = true)
	{
		if (!Clicked(hud, x, y, width, height))
		{
			return false;
		}
		ButtonSound?.Invoke(enabled ? ButtonSoundKind.Click : ButtonSoundKind.Denied);
		return enabled;
	}

	public static void Place(HudElement hud, float x, float y)
	{
		if (hud != null)
		{
			_x = x + hud.Entry.RootX;
			_y = y + hud.Entry.RootY;
			_placed = true;
		}
	}

	internal static void Update()
	{
		CoversBefore.Clear();
		CoversBefore.AddRange(CoversNow);
		CoversNow.Clear();
		_inPopup = 0;
		if (Toggles.Count == 0 && Holds.Count == 0 && !_shown)
		{
			return;
		}
		if (Toggles.Count > 0)
		{
			bool held = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl);
			bool pressed = UnityEngine.Input.GetKeyDown(KeyCode.LeftControl) || UnityEngine.Input.GetKeyDown(KeyCode.RightControl);
			bool released = UnityEngine.Input.GetKeyUp(KeyCode.LeftControl) || UnityEngine.Input.GetKeyUp(KeyCode.RightControl);
			foreach (PointerToggle toggle in Toggles)
			{
				toggle.Update(held, pressed, released, Frame.UnscaledTime);
			}
		}
		bool flag = false;
		foreach (PointerHold hold in Holds)
		{
			flag |= hold.Active;
		}
		if (flag)
		{
			flag = InLevelPlay();
		}
		if (flag)
		{
			if (_lease == null || !_lease.IsHeld)
			{
				_lease = InputLease.Take("HawChow.NativeSpectator.Core");
				_lease.Block(Blocked);
			}
			if (_view == null)
			{
				_view = Hud.Add(ModIds.Join("HawChow.NativeSpectator.Core", "Pointer"), new PointerView(), new HudSlot(HudRegion.World));
			}
			Move();
		}
		else if (_shown)
		{
			_lease?.Dispose();
			_lease = null;
			if (_freed)
			{
				_freed = false;
				if (InLevelPlay())
				{
					if (InputMapper.Current != null)
					{
						InputMapper.Current.m_mouseLocked = true;
					}
					Cursor.lockState = CursorLockMode.Locked;
					Cursor.visible = false;
				}
			}
		}
		if (_view != null)
		{
			_view.Visible = flag;
		}
		_shown = flag;
		if (!flag || (!UnityEngine.Input.GetMouseButton(0) && !UnityEngine.Input.GetMouseButtonUp(0)))
		{
			_pressing = false;
		}
		else if (UnityEngine.Input.GetMouseButtonDown(0))
		{
			_pressing = true;
			_downX = _x;
			_downY = _y;
		}
		_hoverBefore = _hoverNow;
		_hoverNow = 0;
	}

	private static void Move()
	{
		_freed = true;
		if (InputMapper.Current != null)
		{
			InputMapper.Current.m_mouseLocked = false;
		}
		bool flag = Cursor.lockState != CursorLockMode.Locked;
		Cursor.lockState = CursorLockMode.Confined;
		Cursor.visible = false;
		if (!Edges(out var left, out var bottom, out var right, out var top))
		{
			return;
		}
		if (!_placed)
		{
			_x = (left + right) / 2f;
			_y = (bottom + top) / 2f;
			_placed = true;
		}
		if (!flag)
		{
			float num = Speed * (right - left) / (float)Math.Max(1, Frame.ScreenWidth);
			_x = Math.Clamp(_x + UnityEngine.Input.GetAxisRaw("Mouse X") * num, left, right);
			_y = Math.Clamp(_y + UnityEngine.Input.GetAxisRaw("Mouse y") * num, bottom, top);
			return;
		}
		Vector3 mousePosition = UnityEngine.Input.mousePosition;
		if (!(mousePosition == _mouse) && HudScreen.FromViewport(mousePosition.x / (float)Math.Max(1, Frame.ScreenWidth), mousePosition.y / (float)Math.Max(1, Frame.ScreenHeight), out var x, out var y))
		{
			_mouse = mousePosition;
			_x = x;
			_y = y;
		}
	}

	private static bool InLevelPlay()
	{
		if (GameEventSources.InLevel)
		{
			return !HudFocus.Away;
		}
		return false;
	}
}
