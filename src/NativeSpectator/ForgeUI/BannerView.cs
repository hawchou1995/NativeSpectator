using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal sealed class BannerView : HudWidget
{
	private const float PopSeconds = 0.18f;

	private const float BlinkSeconds = 0.9f;

	private const float MainPx = 46f;

	private const float SubPx = 18f;

	internal static readonly BannerQueue Queue = new BannerQueue();

	private static readonly List<HudBanner> Handles = new List<HudBanner>();

	private static readonly List<BannerQueue.Request> Expired = new List<BannerQueue.Request>();

	private static BannerView? _view;

	private HudCanvas? _canvas;

	private int _version = -1;

	private Color _colour;

	internal static HudBanner? Register(UIKitMod mod, string name, int priority)
	{
		string text = mod.Full(name, "banner");
		if (text == null)
		{
			return null;
		}
		foreach (HudBanner handle in Handles)
		{
			if (handle.Id == text)
			{
				Plugin.Error("ui-banner-not-added-id-already-registered", "Banner not added: the ID '" + text + "' is already registered.");
				return null;
			}
		}
		if (_view == null)
		{
			_view = Hud.Add(ModIds.Join("HawChow.NativeSpectator.Core", "Banner"), new BannerView(), new HudSlot(HudRegion.CenterBanner, 0, 600f, 100f));
			if (_view == null)
			{
				return null;
			}
			_view.Visible = false;
		}
		HudBanner hudBanner = new HudBanner(text, priority);
		Handles.Add(hudBanner);
		return hudBanner;
	}

	internal static void Unregister(HudBanner banner)
	{
		Queue.Hide(banner, Frame.GameTime);
		Handles.Remove(banner);
	}

	internal static void Request(HudBanner banner, string text, NoticeTone tone, float seconds, string sub)
	{
		Queue.Show(banner, banner.Id, banner.Priority, text, tone, seconds, sub, Frame.GameTime);
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
		_version = -1;
	}

	internal override void Prepare(HudElement hud, float now)
	{
		Expired.Clear();
		Queue.Tick(now, Expired);
		BannerQueue.Request current = Queue.Current;
		hud.Visible = current != null;
		if (current != null && Queue.Version != _version)
		{
			_version = Queue.Version;
			_colour = ((current.Tone == NoticeTone.Info) ? UIKitColors.Bright : UIKitColors.Of(current.Tone));
			Hud.SetSlot(hud, new HudSlot(HudRegion.CenterBanner, current.Priority, TextWidth.Estimate(current.Text, 46f) + 40f, (current.Sub.Length > 0) ? 110f : 80f));
		}
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		BannerQueue.Request current = Queue.Current;
		float num = now - Queue.Started;
		if (current == null || current.Text.Length == 0)
		{
			_canvas.End();
			return;
		}
		float num2 = ((num < 0.9f) ? (0.3f + 0.7f * Ease.Blink(num, 3.4f)) : 1f);
		if (num >= current.Seconds)
		{
			num2 *= 1f - Ease.InCubic((num - current.Seconds) / 0.5f);
		}
		float num3 = 0.75f + 0.25f * Ease.OutBack(num / 0.18f);
		float num4 = 46f * num3;
		float width = TextWidth.Estimate(current.Text, num4) * Ease.OutCubic(num / 0.35f);
		_canvas.Text(current.Text, 0f, 0f, num4, UIKitColors.Faded(_colour, num2), HudAlign.Centre, bold: true);
		_canvas.Rect(0f, (0f - num4) * 0.62f, width, 2f, UIKitColors.Faded(UIKitColors.Accent, num2));
		if (current.Sub.Length > 0)
		{
			_canvas.Text(current.Sub, 0f, (0f - num4) * 0.62f - 20f, 18f, UIKitColors.Faded(UIKitColors.Text, num2), HudAlign.Centre);
		}
		_canvas.End();
	}
}
