using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudWheel : HudWidget
{
	private enum ShapeKind : byte
	{
		Fill,
		Edge,
		Soft,
		Ticks
	}

	private const float RadiusPx = 230f;

	private const float Lift = 6f;

	private const float Grow = 0.035f;

	private const float CloseSeconds = 0.14f;

	private const float Reach = 1.15f;

	private const float OpenSeconds = 0.18f;

	private const float SlotSeconds = 0.14f;

	private const float SlotDelay = 0.022f;

	private const float ArriveLift = -14f;

	private const float TickDegreesPerSecond = 2.5f;

	private const float FaceOuter = 0.88f;

	private const float RimInner = 0.9f;

	private const float RimOuter = 0.925f;

	private const float RimLitOuter = 0.965f;

	private const float TicksScale = 1.06f;

	private const float HubRingInner = 0.965f;

	private const float NumberRadius = 0.8f;

	private const float NumberBack = 0.2f;

	private static readonly InputAction[] Blocked = new InputAction[23]
	{
		InputAction.LookHorizontal,
		InputAction.LookVertical,
		InputAction.Fire,
		InputAction.Aim,
		InputAction.Reload,
		InputAction.Use,
		InputAction.Melee,
		InputAction.ScrollItems,
		InputAction.ScrollItemLeft,
		InputAction.ScrollItemRight,
		InputAction.SelectStandard,
		InputAction.SelectSpecial,
		InputAction.SelectMelee,
		InputAction.SelectTool,
		InputAction.SelectConsumable,
		InputAction.SelectResourcePack,
		InputAction.SelectHackingTool,
		InputAction.Flashlight,
		InputAction.NavMarkerPing,
		InputAction.UseOnAlly,
		InputAction.MenuToggle,
		InputAction.ToggleCommunicationMenu,
		InputAction.SelectCommunicationMenu
	};

	private static readonly KeyCode[] Numbers = new KeyCode[8]
	{
		KeyCode.Alpha1,
		KeyCode.Alpha2,
		KeyCode.Alpha3,
		KeyCode.Alpha4,
		KeyCode.Alpha5,
		KeyCode.Alpha6,
		KeyCode.Alpha7,
		KeyCode.Alpha8
	};

	private static readonly KeyCode[] Keypad = new KeyCode[8]
	{
		KeyCode.Keypad1,
		KeyCode.Keypad2,
		KeyCode.Keypad3,
		KeyCode.Keypad4,
		KeyCode.Keypad5,
		KeyCode.Keypad6,
		KeyCode.Keypad7,
		KeyCode.Keypad8
	};

	private static readonly string[] Digits = new string[8] { "1", "2", "3", "4", "5", "6", "7", "8" };

	private static readonly Dictionary<(ShapeKind, int, int, int), Sprite> Wedges = new Dictionary<(ShapeKind, int, int, int), Sprite>();

	private static ConfigEntry<float>? _deadZone;

	private static ConfigEntry<float>? _hoverSeconds;

	private static ConfigEntry<float>? _textScale;

	private static ConfigEntry<bool>? _contrast;

	private readonly WheelControl _control;

	private readonly float[] _hover = new float[8];

	private WheelPage[] _pages = Array.Empty<WheelPage>();

	private HudCanvas? _canvas;

	private InputLease? _lease;

	private int _closedFrame = -1;

	private int _flashSlot = -1;

	private int _shownPage;

	private float _x;

	private float _y;

	private float _closedAt = float.NegativeInfinity;

	private float _openedAt = float.NegativeInfinity;

	private float _pageAt = float.NegativeInfinity;

	public KeyAction Key { get; }

	public Func<bool>? CanOpen { get; set; }

	public bool IsOpen => _control.IsOpen;

	public bool HoldsInput => _lease != null;

	public int Page
	{
		get
		{
			return _control.Page;
		}
		set
		{
			_control.Page = ((_pages.Length != 0) ? ((value % _pages.Length + _pages.Length) % _pages.Length) : 0);
		}
	}

	private static float DeadZone => Math.Clamp(_deadZone?.Value ?? 0.35f, 0.15f, 0.6f);

	private static float HoverSeconds => Math.Clamp(_hoverSeconds?.Value ?? 0.08f, 0f, 0.3f);

	private static float TextScale => Math.Clamp(_textScale?.Value ?? 1f, 0.75f, 2f);

	private static bool HighContrast => _contrast?.Value ?? false;

	public event Action<WheelItem>? Chosen;

	public event Action<WheelItem>? Secondary;

	internal HudWheel(KeyAction key)
	{
		Key = key;
		_control = new WheelControl((int page) => (page < _pages.Length) ? _pages[page].Items.Count : 0, (int page, int slot) => page < _pages.Length && slot < _pages[page].Items.Count && _pages[page].Items[slot].Usable);
		BindSettings();
	}

	public void SetPages(params WheelPage[] pages)
	{
		_pages = pages ?? Array.Empty<WheelPage>();
		_control.Pages = _pages.Length;
		Page = _control.Page;
	}

	public void Highlight(HashSet<string> ids)
	{
		WheelPage[] pages = _pages;
		for (int i = 0; i < pages.Length; i++)
		{
			foreach (WheelItem item in pages[i].Items)
			{
				item.Highlight = ids.Contains(item.Id);
			}
		}
	}

	public void Close()
	{
		if (_control.Close() == WheelStep.Closed)
		{
			Closed(-1);
		}
	}

	private static void BindSettings()
	{
		if (_deadZone == null)
		{
			_deadZone = Settings.Bind("HawChow.NativeSpectator.Core", "Wheel", "DeadZone", 0.35f, "The radius of a wheel's centre, as a share of the wheel (0.15 to 0.6): releasing the key or clicking there chooses nothing.");
		}
		if (_hoverSeconds == null)
		{
			_hoverSeconds = Settings.Bind("HawChow.NativeSpectator.Core", "Wheel", "HoverSeconds", 0.08f, "How long a wheel slot takes to lift out under the pointer, in seconds (0 to 0.3).");
		}
		if (_textScale == null)
		{
			_textScale = Settings.Bind("HawChow.NativeSpectator.Core", "Wheel", "TextScale", 1f, "The size of the texts on a wheel, 0.75 to 2.");
		}
		if (_contrast == null)
		{
			_contrast = Settings.Bind("HawChow.NativeSpectator.Core", "Wheel", "HighContrast", value: false, "Draws wheels with solid dark slots, white texts and a white outline round the hovered slot instead of the accent colour.");
		}
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud, -300, -50, -5, -200)
		{
			Font = UIKitFont.Tech
		};
		BuildShapes();
	}

	internal override void Prepare(HudElement hud, float now)
	{
		try
		{
			Read(hud);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-wheel-failed-closed", base.Id + ": the wheel failed and was closed: " + ex);
			if (_control.IsOpen)
			{
				_control.Close();
				Closed(-1);
			}
		}
		if (_lease != null && !_control.IsOpen && Time.frameCount > _closedFrame && !UnityEngine.Input.GetMouseButton(0) && !UnityEngine.Input.GetMouseButton(1))
		{
			_lease.Dispose();
			_lease = null;
		}
		base.Visible = _control.IsOpen || Frame.UnscaledTime - _closedAt < 0.14f;
	}

	private void Read(HudElement hud)
	{
		_control.DeadZone = DeadZone;
		bool flag = Key.Mode == KeyMode.Hold;
		WheelInput wheelInput = default(WheelInput);
		wheelInput.Open = Key.Pressed;
		wheelInput.End = (flag ? Key.Released : Key.Pressed);
		wheelInput.Lost = !Playing();
		WheelInput input = wheelInput;
		if (_control.IsOpen)
		{
			input.Click = UnityEngine.Input.GetMouseButtonDown(0);
			input.Cancel = UnityEngine.Input.GetMouseButtonDown(1) || UnityEngine.Input.GetKeyDown(KeyCode.Escape);
			for (int i = 0; i < Numbers.Length; i++)
			{
				if (UnityEngine.Input.GetKeyDown(Numbers[i]) || UnityEngine.Input.GetKeyDown(Keypad[i]))
				{
					input.Number = i + 1;
					break;
				}
			}
			float y = UnityEngine.Input.mouseScrollDelta.y;
			input.Scroll = ((y < 0f) ? 1 : ((y > 0f) ? (-1) : 0));
			MovePointer(hud);
			input.X = _x;
			input.Y = _y;
			if (UnityEngine.Input.GetMouseButtonDown(2))
			{
				SecondaryOnHovered();
			}
		}
		switch (_control.Step(in input))
		{
		case WheelStep.Opened:
			_x = (_y = 0f);
			Array.Clear(_hover);
			_flashSlot = -1;
			_openedAt = Frame.UnscaledTime;
			if (_lease == null || !_lease.IsHeld)
			{
				_lease = InputLease.Take("HawChow.NativeSpectator.Core");
				_lease.Block(Blocked);
			}
			break;
		case WheelStep.Chosen:
		{
			Closed(_control.ChosenSlot);
			WheelItem obj = _pages[_control.ChosenPage].Items[_control.ChosenSlot];
			try
			{
				this.Chosen?.Invoke(obj);
				break;
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-wheel-choice-handler-threw", base.Id + ": a wheel choice handler threw: " + ex);
				break;
			}
		}
		case WheelStep.Closed:
			Closed(-1);
			break;
		}
	}

	private void SecondaryOnHovered()
	{
		int hovered = _control.Hovered;
		if (_control.Page >= _pages.Length || hovered < 0 || hovered >= _pages[_control.Page].Items.Count)
		{
			return;
		}
		try
		{
			this.Secondary?.Invoke(_pages[_control.Page].Items[hovered]);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-wheel-secondary-handler-threw", base.Id + ": a wheel secondary handler threw: " + ex);
		}
	}

	private void Closed(int slot)
	{
		_closedFrame = Time.frameCount;
		_closedAt = Frame.UnscaledTime;
		_flashSlot = slot;
	}

	private bool Playing()
	{
		if (UIKitFrame.InPlay())
		{
			return CanOpen?.Invoke() ?? true;
		}
		return false;
	}

	private void MovePointer(HudElement hud)
	{
		if (HudPointer.ScreenBounds(hud, out var left, out var _, out var right, out var _))
		{
			float num = 230f * Unit(hud);
			if (!(num <= 0f))
			{
				float num2 = HudPointer.Speed * (right - left) / (float)Math.Max(1, Frame.ScreenWidth) / num;
				(_x, _y) = WheelMath.Clamp(_x + UnityEngine.Input.GetAxisRaw("Mouse X") * num2, _y + UnityEngine.Input.GetAxisRaw("Mouse y") * num2, 1.15f);
			}
		}
	}

	private static float Unit(HudElement hud)
	{
		if (!(hud.HalfHeight > 0f))
		{
			return 1f;
		}
		return hud.HalfHeight / 540f;
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas != null && _canvas.Begin())
		{
			if (_pages.Length != 0 && HudPointer.ScreenBounds(hud, out var left, out var bottom, out var right, out var top))
			{
				Draw((left + right) / 2f, (bottom + top) / 2f, dt);
			}
			_canvas.End();
		}
	}

	private void Draw(float cx, float cy, float dt)
	{
		HudCanvas canvas = _canvas;
		float unit = canvas.Unit;
		float unscaledTime = Frame.UnscaledTime;
		float deadZone = DeadZone;
		float textScale = TextScale;
		bool highContrast = HighContrast;
		bool isOpen = _control.IsOpen;
		float num = (isOpen ? Ease.OutCubic(Math.Clamp((unscaledTime - _openedAt) / 0.18f, 0f, 1f)) : 1f);
		float num2 = (isOpen ? num : Math.Clamp(1f - (unscaledTime - _closedAt) / 0.14f, 0f, 1f));
		float num3 = 230f * unit * (isOpen ? (0.9f + 0.1f * num) : (1f + 0.03f * (1f - num2)));
		if (_shownPage != _control.Page)
		{
			_shownPage = _control.Page;
			_pageAt = unscaledTime;
		}
		WheelPage wheelPage = _pages[Math.Min(_control.Page, _pages.Length - 1)];
		int count = wheelPage.Items.Count;
		int num4 = (isOpen ? _control.Hovered : _flashSlot);
		float hoverSeconds = HoverSeconds;
		float num5 = deadZone + 0.03f;
		Sprite[] array = PageShapes(wheelPage, count, num5);
		Sprite sprite = array[0];
		Sprite sprite2 = array[1];
		Sprite sprite3 = array[2];
		Sprite sprite4 = array[3];
		Color colour = (highContrast ? Color.white : UIKitColors.Cockpit);
		Color colour2 = (highContrast ? new Color(0f, 0f, 0f, 0.5f) : new Color(UIKitColors.Shade.r, UIKitColors.Shade.g, UIKitColors.Shade.b, 0.5f));
		canvas.Sprite(Shape(ShapeKind.Soft, 1, 0f, 1f), cx, cy, num3 * 2.7f, num3 * 2.7f, UIKitColors.Faded(colour2, num2));
		float num6 = num3 * 2f * 1.06f;
		canvas.Sprite(Shape(ShapeKind.Ticks, 1, 0f, 1f), cx, cy, num6, num6, UIKitColors.Faded(colour, 0.42f * num2), unscaledTime * 2.5f);
		float num7 = unscaledTime - Math.Max(_openedAt, _pageAt);
		float num8 = (float)Math.PI / (float)Math.Max(1, count);
		for (int i = 0; i < count; i++)
		{
			WheelItem wheelItem = wheelPage.Items[i];
			_hover[i] = WheelMath.Approach(_hover[i], (i == num4) ? 1f : 0f, dt, hoverSeconds);
			float num9 = _hover[i];
			float num10 = (isOpen ? Ease.OutCubic(Math.Clamp((num7 - (float)i * 0.022f) / 0.14f, 0f, 1f)) : 1f);
			float num11 = num2 * num10;
			if (!(num11 <= 0f))
			{
				(float X, float Y) tuple = WheelMath.Direction(i, count);
				float item = tuple.X;
				float item2 = tuple.Y;
				float num12 = (6f * num9 + (1f - num10) * -14f) * unit;
				float num13 = 2f * num3 * (1f + 0.035f * num9);
				float num14 = cx + item * num12;
				float num15 = cy + item2 * num12;
				float degrees = (float)(-i) * 360f / (float)count;
				bool flag = !isOpen && i == _flashSlot;
				float num16 = Math.Max(flag ? 1f : num9, wheelItem.Highlight ? (0.6f + 0.25f * MathF.Sin(unscaledTime * 6f)) : 0f);
				Color color = (highContrast ? new Color(0f, 0f, 0f, wheelItem.Usable ? 0.82f : 0.55f) : UIKitColors.Faded(UIKitColors.Plate, wheelItem.Usable ? 0.66f : 0.4f));
				if (!highContrast && num16 > 0f)
				{
					color = Color.Lerp(color, UIKitColors.Faded(UIKitColors.Accent, flag ? 0.8f : 0.34f), num16);
				}
				canvas.Sprite(sprite, num14, num15, num13, num13, UIKitColors.Faded(color, num11), degrees);
				Color colour3 = Color.Lerp(UIKitColors.Faded(colour, wheelItem.Usable ? 0.34f : 0.14f), highContrast ? Color.white : UIKitColors.Accent, num16);
				canvas.Sprite(sprite2, num14, num15, num13, num13, UIKitColors.Faded(colour3, num11), degrees);
				canvas.Sprite(sprite3, num14, num15, num13, num13, UIKitColors.Faded(colour, (wheelItem.Usable ? 0.5f : 0.16f) * (1f - num16) * num11), degrees);
				if (num16 > 0f)
				{
					canvas.Sprite(sprite4, num14, num15, num13, num13, UIKitColors.Faded(flag ? Color.white : (highContrast ? Color.white : UIKitColors.Accent), num16 * num11), degrees);
				}
				float num17 = num3 * (1f + 0.035f * num9);
				float num18 = (num5 + 0.88f) / 2f * num17;
				float x = num14 + item * num18;
				float y = num15 + item2 * num18;
				Color colour4 = (wheelItem.Usable ? Color.Lerp(UIKitColors.Faded(colour, 0.96f), Color.white, num16) : (highContrast ? new Color(1f, 1f, 1f, 0.5f) : UIKitColors.Faded(colour, 0.32f)));
				colour4 = UIKitColors.Faded(colour4, num11);
				if (wheelItem.Icon != null)
				{
					float num19 = num17 * (0.88f - num5) * 0.82f * (1f + 0.1f * num9);
					canvas.Icon(wheelItem.Icon, x, y, num19, num19, colour4);
				}
				else
				{
					canvas.Text(Show(wheelItem.Name), x, y, 15f * textScale, colour4, HudAlign.Centre, num9 > 0.5f);
				}
				float x2 = ((float)i * 2f + 1f - 0.2f) * num8;
				float num20 = num17 * 0.8f;
				canvas.Text(Digits[i], num14 + MathF.Sin(x2) * num20, num15 + MathF.Cos(x2) * num20, 11f * textScale, UIKitColors.Faded((!(num16 > 0.5f)) ? UIKitColors.Faded(colour, highContrast ? 1f : 0.55f) : (highContrast ? Color.white : UIKitColors.Accent), num11), HudAlign.Centre, num16 > 0.5f);
			}
		}
		float num21 = 2f * deadZone * num3 * 0.92f;
		canvas.Sprite(Shape(ShapeKind.Fill, 1, 0f, 1f), cx, cy, num21, num21, UIKitColors.Faded(highContrast ? Color.black : UIKitColors.Plate, (highContrast ? 0.9f : 0.82f) * num2));
		canvas.Sprite(Shape(ShapeKind.Fill, 1, 0.965f, 1f), cx, cy, num21, num21, UIKitColors.Faded(colour, 0.6f * num2));
		bool flag2 = num4 >= 0 && num4 < count;
		string text = (flag2 ? Show(wheelPage.Items[num4].Name) : Show(wheelPage.Title));
		bool flag3 = _pages.Length > 1;
		canvas.Text(text, cx, cy + (flag3 ? (7f * unit * textScale) : 0f), (flag2 ? 20f : 17f) * textScale, UIKitColors.Faded((highContrast || flag2) ? Color.white : UIKitColors.Faded(colour, 0.92f), num2), HudAlign.Centre, flag2);
		if (flag3)
		{
			float num22 = 15f * unit;
			float num23 = cx - (float)(_pages.Length - 1) * num22 / 2f;
			for (int j = 0; j < _pages.Length; j++)
			{
				bool flag4 = j == _control.Page;
				canvas.Cell(num23 + (float)j * num22, cy - 15f * unit * textScale, 12f * unit, (flag4 ? 6f : 4f) * unit, UIKitColors.Faded(flag4 ? (highContrast ? Color.white : UIKitColors.Accent) : UIKitColors.Faded(colour, 0.3f), num2));
			}
		}
		if (isOpen)
		{
			float x3 = cx + _x * num3;
			float y2 = cy + _y * num3;
			float num24 = MathF.Sqrt(_x * _x + _y * _y);
			if (num24 > deadZone * 0.92f)
			{
				float num25 = _x / num24;
				float num26 = _y / num24;
				float num27 = deadZone * num3 * 0.92f + 13f * unit;
				float num28 = num27 - 10f * unit;
				float num29 = 9f * unit;
				Color colour5 = UIKitColors.Faded(highContrast ? Color.white : UIKitColors.Accent, num);
				canvas.Line(cx + num25 * num28 - num26 * num29, cy + num26 * num28 + num25 * num29, cx + num25 * num27, cy + num26 * num27, 2.5f * unit, colour5);
				canvas.Line(cx + num25 * num28 + num26 * num29, cy + num26 * num28 - num25 * num29, cx + num25 * num27, cy + num26 * num27, 2.5f * unit, colour5);
			}
			canvas.Sprite(UIKitSprites.Pixel, x3, y2, 12f * unit, 12f * unit, UIKitColors.Shade, 45f);
			canvas.Sprite(UIKitSprites.Pixel, x3, y2, 7f * unit, 7f * unit, highContrast ? Color.white : UIKitColors.Bright, 45f);
		}
	}

	private static Sprite[] PageShapes(WheelPage page, int count, float inner)
	{
		int num = (int)MathF.Round(inner * 200f);
		Sprite[] shapes = page.Shapes;
		if (shapes != null && page.ShapesKey == num && !shapes[0].WasCollected && !shapes[1].WasCollected && !shapes[2].WasCollected && !shapes[3].WasCollected)
		{
			return shapes;
		}
		page.ShapesKey = num;
		return page.Shapes = new Sprite[4]
		{
			Shape(ShapeKind.Fill, count, inner, 0.88f),
			Shape(ShapeKind.Edge, count, inner, 0.88f),
			Shape(ShapeKind.Fill, count, 0.9f, 0.925f),
			Shape(ShapeKind.Fill, count, 0.9f, 0.965f)
		};
	}

	private void BuildShapes()
	{
		float deadZone = DeadZone;
		Shape(ShapeKind.Soft, 1, 0f, 1f);
		Shape(ShapeKind.Ticks, 1, 0f, 1f);
		Shape(ShapeKind.Fill, 1, 0f, 1f);
		Shape(ShapeKind.Fill, 1, 0.965f, 1f);
		WheelPage[] pages = _pages;
		for (int i = 0; i < pages.Length; i++)
		{
			int count = pages[i].Items.Count;
			Shape(ShapeKind.Fill, count, deadZone + 0.03f, 0.88f);
			Shape(ShapeKind.Edge, count, deadZone + 0.03f, 0.88f);
			Shape(ShapeKind.Fill, count, 0.9f, 0.925f);
			Shape(ShapeKind.Fill, count, 0.9f, 0.965f);
		}
	}

	private static Sprite Shape(ShapeKind kind, int count, float inner, float outer)
	{
		count = Math.Clamp(count, 1, 8);
		(ShapeKind, int, int, int) key = (kind, count, (int)MathF.Round(inner * 200f), (int)MathF.Round(outer * 200f));
		if (Wedges.TryGetValue(key, out Sprite value) && value != null && !value.WasCollected)
		{
			return value;
		}
		float half = (float)Math.PI / (float)count;
		float from = inner / 2f;
		float to = outer / 2f;
		value = NativeUi.Build("ForgeUI.Wheel." + kind.ToString() + count + "." + key.Item3 + "." + key.Item4, 512, 512, 512f, delegate(int px, int py)
		{
			float num = 0f;
			for (int i = 0; i < 2; i++)
			{
				for (int j = 0; j < 2; j++)
				{
					float num2 = ((float)px + ((float)j + 0.5f) / 2f) / 512f - 0.5f;
					float num3 = ((float)py + ((float)i + 0.5f) / 2f) / 512f - 0.5f;
					float num4 = MathF.Sqrt(num2 * num2 + num3 * num3);
					switch (kind)
					{
					case ShapeKind.Soft:
						if (num4 < 0.5f)
						{
							float num11 = 1f - num4 / 0.5f;
							num += num11 * num11 * (3f - 2f * num11);
						}
						break;
					case ShapeKind.Ticks:
						if (!(num4 > 0.5f) && !(num4 < 0.47f))
						{
							float num8 = (MathF.Atan2(num2, num3) * 57.29578f + 360f) % 360f;
							float num9 = num8 % 30f;
							if (MathF.Min(num9, 30f - num9) * 0.01745f * num4 < 0.0018f)
							{
								num += 1f;
							}
							else
							{
								float num10 = num8 % 6f;
								if (num4 >= 0.485f && MathF.Min(num10, 6f - num10) * 0.01745f * num4 < 0.0011f)
								{
									num += 1f;
								}
							}
						}
						break;
					default:
						if (!(num4 > to) && !(num4 < from))
						{
							float num5 = MathF.Min(num4 - from, to - num4);
							if (count > 1)
							{
								float num6 = MathF.Abs(MathF.Atan2(num2, num3));
								if (num6 > half)
								{
									break;
								}
								float num7 = num4 * MathF.Sin(half - num6) - 0.008f;
								if (num7 < 0f)
								{
									break;
								}
								num5 = MathF.Min(num5, num7);
							}
							if (kind == ShapeKind.Fill || num5 < 0.0032f)
							{
								num += 1f;
							}
						}
						break;
					}
				}
			}
			return num / 4f;
		});
		Wedges[key] = value;
		return value;
	}
}
