using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudWaypoints : HudWidget
{
	private const float MarkSize = 11f;

	private const float LabelPx = 15f;

	private const float DistancePx = 14f;

	private const float ArrowSize = 22f;

	private static readonly List<HudWaypoints> All = new List<HudWaypoints>();

	private readonly WaypointBook _book;

	private readonly Waypoint[] _points;

	private HudCanvas? _canvas;

	private int _tickFrame = -10;

	public int Capacity => _book.Capacity;

	public int Count => _book.Count;

	public bool ShowDistance { get; set; } = true;

	public bool EdgeArrow { get; set; } = true;

	public bool Bearing { get; set; }

	public bool Above { get; set; }

	public Color Colour { get; set; } = UIKitColors.Accent;

	public Color BarColour { get; set; } = UIKitColors.Bright;

	public float FadeStart { get; set; }

	public float FadeEnd { get; set; }

	internal HudWaypoints(int capacity)
	{
		_book = new WaypointBook(capacity);
		_points = new Waypoint[_book.Capacity];
		All.Add(this);
	}

	public WaypointId Add(in Waypoint point)
	{
		WaypointId dropped;
		WaypointId result = _book.Add(out dropped);
		_points[result.Slot] = point;
		return result;
	}

	public bool Set(WaypointId id, in Waypoint point)
	{
		int num = _book.SlotOf(id);
		if (num < 0)
		{
			return false;
		}
		_points[num] = point;
		return true;
	}

	public bool Move(WaypointId id, Vector3 position)
	{
		int num = _book.SlotOf(id);
		if (num < 0)
		{
			return false;
		}
		_points[num].Position = position;
		return true;
	}

	public bool Contains(WaypointId id)
	{
		return _book.Contains(id);
	}

	public bool Remove(WaypointId id)
	{
		int num = _book.SlotOf(id);
		if (num < 0)
		{
			return false;
		}
		_points[num] = default(Waypoint);
		return _book.Remove(id);
	}

	public void Clear()
	{
		_book.Clear();
		Array.Clear(_points);
	}

	internal override void Build(HudElement hud)
	{
		hud.Effects = false;
		_canvas = new HudCanvas(hud);
	}

	private static bool Locate(in Waypoint point, out Vector3 at)
	{
		at = point.Position;
		Transform follow = point.Follow;
		if (follow != null)
		{
			if (NativeObjects.Gone(follow))
			{
				return false;
			}
			at = EngineCalls.Position(follow);
		}
		at.y += point.Lift;
		return true;
	}

	private static float Reach(in Waypoint point, bool distance)
	{
		bool hasValue = point.Bar.HasValue;
		if (point.Row && point.Icon != null)
		{
			return 13.200001f + (hasValue ? 12f : 0f) + (distance ? 14f : 0f);
		}
		if (distance)
		{
			return 25.3f + (hasValue ? 10f : 0f) + 7f;
		}
		if (hasValue)
		{
			return 27.3f;
		}
		if (!(point.Icon != null))
		{
			return 11f;
		}
		return 13.200001f;
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		_tickFrame = Frame.Count;
		if (_book.Count == 0 || !WorldView.Read(out var clip, out var eye) || hud.HalfWidth <= 0f)
		{
			_canvas.End();
			return;
		}
		float inset = Plugin.HudSafeMargin + 22f;
		for (int i = 0; i < _points.Length; i++)
		{
			if (!_book.Used(i))
			{
				continue;
			}
			ref Waypoint reference = ref _points[i];
			if (!Locate(in reference, out var at))
			{
				continue;
			}
			float num = at.x - eye.x;
			float num2 = at.y - eye.y;
			float num3 = at.z - eye.z;
			float num4 = MathF.Sqrt(num * num + num2 * num2 + num3 * num3);
			float hudX;
			float hudY;
			float angle;
			float alpha;
			WaypointPlace waypointPlace = WaypointMath.Place(in clip, at.x, at.y, at.z, hud.HalfWidth, hud.HalfHeight, inset, num4, FadeStart, FadeEnd, reference.EdgeArrow ?? EdgeArrow, out hudX, out hudY, out angle, out alpha);
			if (waypointPlace == WaypointPlace.Hidden)
			{
				continue;
			}
			Color colour = UIKitColors.Faded(reference.Colour ?? Colour, alpha);
			string text = (ShowDistance ? NumberText.Meters((int)MathF.Round(num4)) : "");
			if (waypointPlace == WaypointPlace.Edge)
			{
				_canvas.Sprite(UIKitSprites.ArrowGlyph(ArrowDirection.Up), hudX, hudY, 22f, 22f, colour, angle - 90f);
				if (text.Length > 0)
				{
					float num5 = -24.2f;
					float x = angle * ((float)Math.PI / 180f);
					_canvas.Text(text, hudX + MathF.Cos(x) * num5, hudY + MathF.Sin(x) * num5, 14f, UIKitColors.Faded(UIKitColors.Text, alpha), HudAlign.Centre);
				}
				continue;
			}
			if (Above)
			{
				hudY += Reach(in reference, text.Length > 0);
			}
			string text2 = ((reference.Row && reference.Icon != null) ? Show(reference.Label) : "");
			if (text2.Length > 0)
			{
				float num6 = 26.400002f;
				float num7 = hudX - (num6 + 6f + _canvas.TextWidth(text2, 15f)) / 2f;
				_canvas.Icon(reference.Icon, num7 + num6 / 2f, hudY, num6, num6, colour);
				_canvas.Text(text2, num7 + num6 + 6f, hudY, 15f, UIKitColors.Faded(UIKitColors.Bright, alpha));
			}
			else if (reference.Icon != null)
			{
				_canvas.Icon(reference.Icon, hudX, hudY, 26.400002f, 26.400002f, colour);
			}
			else if (reference.Kind == CompassPointKind.Here)
			{
				_canvas.Sprite(UIKitSprites.Pixel, hudX, hudY, 11f, 11f, colour, 45f);
				_canvas.Sprite(UIKitSprites.Outline, hudX, hudY, 22f, 22f, UIKitColors.Faded(colour, 0.6f), 45f);
			}
			else
			{
				_canvas.Plate(hudX, hudY, 24.2f, 24.2f, 3f, UIKitColors.Faded(UIKitColors.Plate, 0.55f * alpha));
				ReadOnlySpan<float> readOnlySpan = CompassPoints.Glyph(reference.Kind);
				for (int j = 0; j + 3 < readOnlySpan.Length; j += 4)
				{
					_canvas.Line(hudX + readOnlySpan[j] * 11f * 0.8f, hudY + readOnlySpan[j + 1] * 11f * 0.8f, hudX + readOnlySpan[j + 2] * 11f * 0.8f, hudY + readOnlySpan[j + 3] * 11f * 0.8f, 1.6f, colour);
				}
			}
			string text3 = ((text2.Length > 0) ? "" : Show(reference.Label));
			if (text3.Length > 0)
			{
				_canvas.Text(text3, hudX, hudY + 25.3f, 15f, UIKitColors.Faded(UIKitColors.Bright, alpha), HudAlign.Centre);
			}
			float num8 = hudY - ((text2.Length > 0) ? 15.4f : 25.3f);
			float? bar = reference.Bar;
			if (bar.HasValue)
			{
				float valueOrDefault = bar.GetValueOrDefault();
				valueOrDefault = Ease.Clamp01(valueOrDefault);
				_canvas.Rect(hudX, num8, 44f, 4f, UIKitColors.Faded(UIKitColors.Shade, alpha));
				if (valueOrDefault > 0f)
				{
					_canvas.Rect(hudX - 22f + 44f * valueOrDefault / 2f, num8, 44f * valueOrDefault, 4f, UIKitColors.Faded(BarColour, alpha));
				}
				num8 -= 10f;
			}
			if (text.Length > 0)
			{
				_canvas.Text(text, hudX, num8, 14f, UIKitColors.Faded(UIKitColors.Text, alpha), HudAlign.Centre);
			}
		}
		_canvas.End();
	}

	internal static bool AddToCompass(CompassReading reading)
	{
		int count = Frame.Count;
		for (int i = 0; i < All.Count; i++)
		{
			HudWaypoints hudWaypoints = All[i];
			if (count - hudWaypoints._tickFrame > 1)
			{
				continue;
			}
			for (int j = 0; j < hudWaypoints._points.Length; j++)
			{
				if (!hudWaypoints._book.Used(j))
				{
					continue;
				}
				ref Waypoint reference = ref hudWaypoints._points[j];
				if ((reference.Bearing ?? hudWaypoints.Bearing) && Locate(in reference, out var at))
				{
					Color color = reference.Colour ?? hudWaypoints.Colour;
					if (!reading.Add(at.x, at.y, at.z, reference.Kind, -1, playerColour: false, color.r, color.g, color.b, mod: true))
					{
						return false;
					}
				}
			}
		}
		return true;
	}
}
