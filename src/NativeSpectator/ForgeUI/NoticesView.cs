using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

internal sealed class NoticesView : HudWidget
{
	internal const int Capacity = 6;

	private const float LinePx = 16f;

	private const float SlabHeight = 26f;

	private const float Step = 32f;

	private const float PadX = 14f;

	private const float EdgeWidth = 3f;

	private const float SlideDistance = 36f;

	private const float Width = 420f;

	internal static readonly NoticeQueue Queue = new NoticeQueue(6);

	private static readonly List<HudNotices> Handles = new List<HudNotices>();

	private static NoticesView? _view;

	private HudCanvas? _canvas;

	private bool _drawn;

	private int _count = -1;

	internal static HudNotices? Register(UIKitMod mod, string name)
	{
		string text = mod.Full(name, "notices");
		if (text == null)
		{
			return null;
		}
		foreach (HudNotices handle in Handles)
		{
			if (handle.Id == text)
			{
				Plugin.Error("ui-notices-not-added-id-already-registered", "Notices not added: the ID '" + text + "' is already registered.");
				return null;
			}
		}
		if (_view == null)
		{
			_view = Hud.Add(ModIds.Join("HawChow.NativeSpectator.Core", "Notices"), new NoticesView(), new HudSlot(HudRegion.Notices, 0, 420f, 32f));
			if (_view == null)
			{
				return null;
			}
			_view.Visible = false;
		}
		HudNotices hudNotices = new HudNotices(text);
		Handles.Add(hudNotices);
		return hudNotices;
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
		_drawn = false;
	}

	internal override void Prepare(HudElement hud, float now)
	{
		Queue.Tick(now);
		hud.Visible = Queue.Count > 0 || _drawn;
		if (Queue.Count != _count)
		{
			_count = Queue.Count;
			Hud.SetSlot(hud, new HudSlot(HudRegion.Notices, 0, 420f, (float)Math.Max(1, _count) * 32f));
		}
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || (Queue.Count == 0 && !_drawn) || !_canvas.Begin())
		{
			return;
		}
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		float num = ((tuple.Y <= 0) ? (-1f) : 1f);
		for (int i = 0; i < Queue.Count; i++)
		{
			string text = Queue.Text(i);
			float alpha = Queue.Alpha(i, now);
			float num2 = (1f - Queue.Slide(i, now)) * 36f;
			float num3 = TextWidth.Estimate(text, 16f) + 28f + 3f;
			float num4 = ScreenMath.Span(item, num3) + ((item > 0) ? (0f - num2) : ((item < 0) ? num2 : 0f));
			float y = num * ((float)i * 32f + 13f);
			Color colour = UIKitColors.Of(Queue.Tone(i));
			_canvas.Rect(num4 + num3 / 2f, y, num3, 26f, UIKitColors.Faded(UIKitColors.Shade, alpha));
			float x = ((item < 0) ? (num4 + num3 - 1.5f) : (num4 + 1.5f));
			_canvas.Rect(x, y, 3f, 26f, UIKitColors.Faded(colour, alpha));
			Color colour2 = UIKitColors.Faded(UIKitColors.Bright, alpha);
			if (item < 0)
			{
				_canvas.Text(text, num4 + num3 - 3f - 14f, y, 16f, colour2, HudAlign.Right);
			}
			else
			{
				_canvas.Text(text, num4 + 3f + 14f, y, 16f, colour2);
			}
		}
		_drawn = Queue.Count > 0;
		_canvas.End();
	}
}
