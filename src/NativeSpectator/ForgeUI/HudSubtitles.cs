using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class HudSubtitles : HudWidget
{
	private const float InSeconds = 0.15f;

	private const float OutSeconds = 0.3f;

	private readonly List<string> _lines = new List<string>();

	private HudCanvas? _canvas;

	private int _version = -1;

	private float _width = -1f;

	private float _shownAt = -10f;

	private float _endedAt = -10f;

	private bool _wasVisible;

	private string _speaker = "";

	private static readonly string[] Prisoners = new string[4] { "woods", "dauda", "hackett", "bishop" };

	private int _speakerSlot = -1;

	private string _speakerFrom = "";

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public Color SpeakerColour { get; set; } = UIKitColors.Orange;

	public Color TextColour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.95f);

	public Color Backing { get; set; } = UIKitColors.Faded(UIKitColors.Plate, 0.42f);

	public Color AccentBar { get; set; } = Color.clear;

	public float Chamfer { get; set; }

	public float TextPx { get; set; } = 20f;

	public float SpeakerPx { get; set; } = 15f;

	public float Offset { get; set; } = 390f;

	public float MaxWidth { get; set; } = 900f;

	public HudLook? Look { get; set; }

	internal HudSubtitles()
	{
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
		_version = -1;
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		HudLook look = Look;
		if (look != null)
		{
			TickLook(hud, look, now);
			return;
		}
		float unit = _canvas.Unit;
		GameSubtitles subtitles = UIKit.Subtitles;
		if (subtitles.Version != _version || _width != MaxWidth)
		{
			if (subtitles.Version != _version)
			{
				_shownAt = now;
			}
			_version = subtitles.Version;
			_width = MaxWidth;
			_speaker = RichText.Plain(RichText.StripTags(subtitles.Speaker));
			TextWrap.Lines(RichText.StripTags(subtitles.Text), TextPx, MaxWidth, 4, _lines);
			for (int i = 0; i < _lines.Count; i++)
			{
				_lines[i] = RichText.Plain(_lines[i]);
			}
		}
		bool visible = subtitles.Visible;
		if (_wasVisible && !visible)
		{
			_endedAt = now;
		}
		_wasVisible = visible;
		float num = (visible ? 1f : (1f - Ease.Clamp01((now - _endedAt) / 0.3f)));
		if (num > 0f && _lines.Count > 0)
		{
			float num2 = 1f - Ease.OutCubic(Ease.Clamp01((now - _shownAt) / 0.15f));
			float num3 = (TextPx + 6f) * unit;
			float num4 = ((_speaker.Length > 0) ? ((SpeakerPx + 6f) * unit) : 0f);
			float num5 = (float)_lines.Count * num3 + num4;
			float num6 = (0f - Offset) * unit - num2 * 8f * unit;
			float alpha = num * (1f - num2);
			float num7 = 0f;
			foreach (string line in _lines)
			{
				num7 = Math.Max(num7, _canvas.TextWidth(line, TextPx));
			}
			float num8 = num7 + 36f * unit;
			if (Backing.a > 0f)
			{
				_canvas.Plate(0f, num6, num8, num5 + 14f * unit, Chamfer * unit, UIKitColors.Faded(Backing, alpha));
			}
			if (AccentBar.a > 0f)
			{
				_canvas.Rect((0f - num8) / 2f + unit, num6, 2f * unit, num5 + 6f * unit, UIKitColors.Faded(AccentBar, alpha));
			}
			float num9 = num6 + num5 / 2f;
			if (_speaker.Length > 0)
			{
				num9 -= num4 / 2f;
				_canvas.Text(_speaker, 0f, num9, SpeakerPx, UIKitColors.Faded(SpeakerColour, alpha), HudAlign.Centre, bold: true);
				num9 -= num4 / 2f;
			}
			for (int j = 0; j < _lines.Count; j++)
			{
				num9 -= num3 / 2f;
				_canvas.Text(_lines[j], 0f, num9, TextPx, UIKitColors.Faded(TextColour, alpha), HudAlign.Centre);
				num9 -= num3 / 2f;
			}
		}
		_canvas.End();
	}

	private void TickLook(HudElement hud, HudLook look, float now)
	{
		HudCanvas c = _canvas;
		if (!GameHudSettings.Show(HudPart.Subtitles))
		{
			c.End();
			return;
		}
		look = look.Scaled(GameHudSettings.Scale(HudPart.Subtitles));
		HudLookDraw.Begin(c, look);
		float num = HudLookDraw.Stage(c, look);
		GameSubtitles subtitles = UIKit.Subtitles;
		float em = look.Em * look.Scale;
		float num2 = look.Meta * look.Scale;
		float num3 = 680f * look.Scale;
		if (subtitles.Version != _version || _width != num3)
		{
			if (subtitles.Version != _version)
			{
				_shownAt = now;
			}
			_version = subtitles.Version;
			_width = num3;
			_speaker = RichText.Plain(RichText.StripTags(subtitles.Speaker)).Trim();
			float u = c.Unit;
			TextWrap.Lines(RichText.Plain(RichText.StripTags(subtitles.Text)), (string t) => c.TextWidth(t, em) / u, num3 - 40f * look.Scale, 4, _lines);
		}
		if ((object)_speakerFrom != _speaker)
		{
			_speakerFrom = _speaker;
			_speakerSlot = Array.IndexOf(Prisoners, _speaker.ToLowerInvariant());
		}
		bool visible = subtitles.Visible;
		if (_wasVisible && !visible)
		{
			_endedAt = now;
		}
		_wasVisible = visible;
		float num4 = (visible ? 1f : (1f - Ease.Clamp01((now - _endedAt) / 0.3f)));
		if (num4 <= 0f || _lines.Count == 0)
		{
			c.End();
			return;
		}
		c.Alpha = num4 * Ease.Clamp01((now - _shownAt) / 0.15f);
		bool flag = look.Panel == HudPanelStyle.Bare;
		Color colour = ((_speakerSlot >= 0) ? UIKit.PlayerColour(_speakerSlot) : look.Accent);
		float num5 = em * c.Unit * 1.3f;
		float num6 = HudLookDraw.Screen(hud).Bottom + look.SubtitlesBottom * num;
		float px = (flag ? num2 : em);
		HudLookDraw.Font(c, look, flag ? look.Label : look.Face);
		float num7 = ((_speaker.Length > 0) ? (c.TextWidth(_speaker, px, !flag) + 8f * num) : 0f);
		HudLookDraw.Font(c, look, look.Face);
		float num8 = 0f;
		for (int i = 0; i < _lines.Count; i++)
		{
			num8 = Math.Max(num8, c.TextWidth(_lines[i], em) + ((i == 0) ? num7 : 0f));
		}
		float num9 = (float)_lines.Count * num5 + (flag ? 0f : (12f * num));
		float num10 = (flag ? 0f : ((look.Stripe > 0f) ? 18f : 10f)) * num;
		float num11 = num8 + num10 + (flag ? 0f : 20f) * num;
		if (!flag)
		{
			c.Plate(0f, num6 + num9 / 2f, num11, num9, 0f, (look.Stripe > 0f) ? look.Plate : look.PlateLight);
			if (look.Stripe > 0f)
			{
				c.Rect((0f - num11) / 2f + look.Stripe * num / 2f, num6 + num9 / 2f, look.Stripe * num, num9, colour);
			}
		}
		float num12 = num6 + num9 - (flag ? 0f : 6f) * num - num5 / 2f;
		int num13 = 0;
		while (num13 < _lines.Count)
		{
			float num14 = c.TextWidth(_lines[num13], em) + ((num13 == 0) ? num7 : 0f);
			float num15 = (0f - num11) / 2f + num10 + (num8 - num14) / 2f;
			if (num13 == 0 && _speaker.Length > 0)
			{
				HudLookDraw.Font(c, look, flag ? look.Label : look.Face);
				c.Text(_speaker, num15, num12, px, UIKitColors.Readable(colour), HudAlign.Left, !flag);
				HudLookDraw.Font(c, look, look.Face);
				num15 += num7;
			}
			c.Text(_lines[num13], num15, num12, em, look.Text);
			num13++;
			num12 -= num5;
		}
		c.Alpha = 1f;
		c.End();
	}
}
