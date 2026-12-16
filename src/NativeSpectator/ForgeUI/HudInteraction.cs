using System;
using UnityEngine;

namespace ForgeUI;

public sealed class HudInteraction : HudWidget
{
	private string _lookMessage = "";

	private int _lookVersion = -1;

	private HudCanvas? _canvas;

	private int _version = -1;

	private string _text = "";

	private string _key = "";

	private string _message = "";

	private string _extra = "";

	private Color _highlight;

	private Color _warning;

	private float _gameHeight;

	private float _messageHeight;

	private float _messageStart = float.NaN;

	private long _gameKey;

	private long _messageKey;

	public HudLook? Look { get; set; }

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public Color TextColour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.92f);

	public Color KeyColour { get; set; } = UIKitColors.Bright;

	public Color RingColour { get; set; } = UIKitColors.Orange;

	public Color DisabledColour { get; set; } = UIKitColors.Amber;

	public Color ScanColour { get; set; } = UIKitColors.Cockpit;

	public Color AlarmColour { get; set; } = UIKitColors.Red;

	public Color HighlightColour { get; set; } = UIKitColors.Orange;

	public float TextPx { get; set; } = 19f;

	public float Offset { get; set; } = 128f;

	public bool Above { get; set; }

	public bool AtGamePrompt { get; set; }

	public bool AtGameMessage { get; set; }

	public bool KeyBox { get; set; }

	public InteractionProgress ProgressStyle { get; set; }

	public Sprite? LeadIcon { get; set; }

	public bool ShowPickups { get; set; } = true;

	private void TickLook(HudLook look)
	{
		HudCanvas canvas = _canvas;
		HudLookDraw.Begin(canvas, look, look.Prose);
		float num = HudLookDraw.Stage(canvas, look);
		GameInteraction interaction = UIKit.Interaction;
		if (interaction.Version != _lookVersion)
		{
			_lookVersion = interaction.Version;
			_text = RichText.Plain(RichText.StripTags(interaction.Text)).Trim();
			_key = RichText.Plain(RichText.StripTags(interaction.Key)).Trim('[', ']', ' ');
			_lookMessage = (interaction.MessageVisible ? interaction.Message.Trim() : "");
			_extra = RichText.Plain(RichText.StripTags(interaction.AdditionalText)).Trim();
		}
		bool flag = look.Panel == HudPanelStyle.Bare;
		bool flag2 = look.Bar == HudBarStyle.Hatched;
		float num2 = look.Em * look.Scale;
		float num3 = look.Body * look.Scale;
		float px = ((flag || flag2) ? num3 : num2);
		float num4 = -50f * num;
		InteractionStyle messageStyle = interaction.MessageStyle;
		bool flag3 = interaction.MessageVisible;
		if (flag3)
		{
			bool flag4 = ((messageStyle == InteractionStyle.Scan || messageStyle == InteractionStyle.ScanAlarm) ? true : false);
			flag3 = flag4;
		}
		bool flag5 = flag3 && (_lookMessage.Length > 0 || interaction.MessageProgress >= 0f);
		if (flag5)
		{
			Color colour = ((messageStyle == InteractionStyle.ScanAlarm) ? look.Danger : look.Scan);
			Line(canvas, look, "", _lookMessage, colour, num4, px, num, flag);
			Hold(canvas, look, num4 - (flag ? 18f : 22f) * num, interaction.MessageProgress, colour, look.ScanTrack, num, flag, flag2);
			num4 -= 44f * num;
		}
		else if (interaction.Visible && (_text.Length > 0 || _key.Length > 0))
		{
			Line(canvas, look, _key, _text, interaction.Usable ? look.Text : look.Warn, num4, px, num, flag);
			if (interaction.Progress >= 0f)
			{
				Hold(canvas, look, num4 - (flag ? 18f : 22f) * num, interaction.Progress, (flag || flag2) ? look.Text : look.Accent, look.Line, num, flag, flag2);
			}
			num4 -= 40f * num;
			if (_extra.Length > 0)
			{
				canvas.Text(_extra, 0f, num4, look.Meta * look.Scale, look.Dim, HudAlign.Centre);
				num4 -= 22f * num;
			}
		}
		if (interaction.MessageVisible && !flag5 && _lookMessage.Length > 0)
		{
			if (messageStyle == InteractionStyle.Warning)
			{
				Warning(canvas, look, _lookMessage, 236f * num, num, flag, flag2);
			}
			else
			{
				canvas.Text(_lookMessage, 0f, num4, num3, look.Text, HudAlign.Centre);
			}
		}
		canvas.End();
	}

	private static void Line(HudCanvas c, HudLook look, string key, string text, Color colour, float y, float px, float s, bool bare)
	{
		float num = ((look.Keys == HudKeyStyle.Outline) ? 26f : ((look.Keys == HudKeyStyle.Rounded) ? 24f : 20f)) * s;
		float num2 = ((key.Length > 0) ? HudLookDraw.Key(c, look, key, 0f, 0f, num, s, selected: true, measureOnly: true) : 0f);
		c.Tracking = (bare ? look.NameTracking : 0f);
		float num3 = ((text.Length > 0) ? c.TextWidth(text, px, look.BoldText) : 0f);
		float num4 = ((num2 > 0f && num3 > 0f) ? (10f * s) : 0f);
		float num5 = num2 + num4 + num3;
		float num6 = ((look.Bar == HudBarStyle.Hatched) ? 14f : 26f) * s;
		if (!bare && num5 > 0f)
		{
			c.Plate(0f, y, num5 + 2f * num6, Math.Max(num, px * c.Unit * 1.25f) + 10f * s, 0f, look.Plate);
		}
		float num7 = (0f - num5) / 2f;
		if (num2 > 0f)
		{
			HudLookDraw.LightKey(c, look, key, num7 + num2 / 2f, y, num, s, look.Body * look.Scale);
			num7 += num2 + num4;
		}
		if (num3 > 0f)
		{
			c.Text(text, num7, y, px, colour, HudAlign.Left, look.BoldText);
		}
		c.Tracking = 0f;
	}

	private static void Hold(HudCanvas c, HudLook look, float y, float value, Color colour, Color track, float s, bool bare, bool hd)
	{
		if (!(value < 0f))
		{
			float num = (bare ? 150f : (hd ? 180f : 200f)) * s;
			float num2 = (bare ? 1f : (hd ? 3f : 4f)) * s;
			value = Ease.Clamp01(value);
			float num3 = ((look.Bar == HudBarStyle.Cells) ? (num2 * 0.36f) : 0f);
			c.Skew(0f, y, num, num2, 0f - num3, track);
			if (value > 0f)
			{
				c.Skew((0f - num) / 2f + num * value / 2f, y, num * value, num2, (0f - num3) * value, colour);
			}
		}
	}

	private static void Warning(HudCanvas c, HudLook look, string text, float y, float s, bool bare, bool hd)
	{
		float num = look.Em * look.Scale;
		Color colour = (hd ? look.Warn : look.Danger);
		if (bare)
		{
			c.Font = look.Label;
		}
		c.Tracking = look.AlarmTracking;
		float num2 = c.TextWidth(text, num, bold: true);
		float num3 = (hd ? 52f : (bare ? 18f : 24f)) * s;
		float num4 = num * c.Unit * 1.3f + 8f * s;
		float num5 = num2 + 2f * num3;
		if (bare)
		{
			c.Rect(0f, y + num4 / 2f, num5, c.Unit, look.Danger);
			c.Rect(0f, y - num4 / 2f, num5, c.Unit, look.Danger);
		}
		else
		{
			c.Plate(0f, y, num5, num4, 0f, hd ? new Color(4f / 51f, 0.08627451f, 8f / 85f, 1f) : look.Plate);
			if (hd)
			{
				float num6 = 34f * s;
				for (float num7 = -1f; num7 <= 1f; num7 += 2f)
				{
					float num8 = num7 * (num5 / 2f - num6 / 2f);
					c.Plate(num8, y, num6, num4, 0f, new Color(4f / 51f, 4f / 51f, 4f / 51f, 1f));
					for (int i = 0; i < 4; i++)
					{
						c.Skew(num8 - num6 / 2f + 4.5f * s + (float)i * 10f * s, y, 7f * s, num4, 0f - num4, look.Warn);
					}
				}
			}
			else
			{
				c.Rect((0f - num5) / 2f + 2.5f * s, y, 5f * s, num4, look.Danger);
				c.Rect(num5 / 2f - 2.5f * s, y, 5f * s, num4, look.Danger);
			}
		}
		c.Text(text, 0f, y, num, colour, HudAlign.Centre, bold: true);
		c.Tracking = 0f;
		c.Font = look.Prose;
	}

	internal HudInteraction()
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
			TickLook(look);
			return;
		}
		float unit = _canvas.Unit;
		GameInteraction interaction = UIKit.Interaction;
		Color highlightColour = HighlightColour;
		Color alarmColour = AlarmColour;
		if (interaction.Version != _version || highlightColour != _highlight || alarmColour != _warning)
		{
			_version = interaction.Version;
			_highlight = highlightColour;
			_warning = alarmColour;
			string highlightHex = ColorUtility.ToHtmlStringRGB(highlightColour);
			string warningHex = ColorUtility.ToHtmlStringRGB(alarmColour);
			_text = RichText.Toned(interaction.Text, highlightHex, warningHex);
			_key = RichText.Plain(RichText.StripTags(interaction.Key)).Trim('[', ']', ' ');
			_message = (interaction.MessageVisible ? RichText.Toned(interaction.Message.Trim(), highlightHex, warningHex) : "");
			_extra = RichText.Toned(interaction.AdditionalText, highlightHex, warningHex);
		}
		float y = (0f - Offset) * unit;
		if (AtGamePrompt && GameHeight(hud, message: false, out var height))
		{
			y = height;
		}
		else if (Above)
		{
			y = Offset * unit - Stack(_canvas, draw: false, unit, 0f, interaction);
		}
		_messageStart = ((AtGameMessage && GameHeight(hud, message: true, out var height2)) ? height2 : float.NaN);
		Stack(_canvas, draw: true, unit, y, interaction);
		_canvas.End();
	}

	private bool GameHeight(HudElement hud, bool message, out float height)
	{
		height = (message ? _messageHeight : _gameHeight);
		InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
		PUI_InteractionPrompt pUI_InteractionPrompt = ((interactionLayer == null || interactionLayer.WasCollected) ? null : (message ? interactionLayer.m_message : interactionLayer.m_interactPrompt));
		Transform root = hud.Root;
		long num = (message ? _messageKey : _gameKey);
		if (pUI_InteractionPrompt == null || pUI_InteractionPrompt.WasCollected || root == null)
		{
			return num != 0;
		}
		long num2 = (long)pUI_InteractionPrompt.Pointer ^ ((long)root.GetInstanceID() << 20) ^ (long)(hud.HalfHeight * 100f);
		if (num2 != num)
		{
			height = root.InverseTransformPoint(pUI_InteractionPrompt.transform.position).y;
			if (message)
			{
				_messageKey = num2;
				_messageHeight = height;
			}
			else
			{
				_gameKey = num2;
				_gameHeight = height;
			}
		}
		return true;
	}

	private float Stack(HudCanvas canvas, bool draw, float u, float y, GameInteraction game)
	{
		HudCanvas hudCanvas = (draw ? canvas : null);
		float result = y;
		float num = TextPx - 4f;
		if (game.Visible && (_text.Length > 0 || _key.Length > 0))
		{
			Color colour = (game.Usable ? TextColour : DisabledColour);
			float num2 = 28f * u;
			float num3 = ((_key.Length > 0) ? Math.Max(30f * u, canvas.TextWidth(_key, TextPx - 2f, bold: true) + 14f * u) : 0f);
			float num4 = canvas.TextWidth(_text, TextPx);
			float num5 = ((LeadIcon != null) ? (30f * u) : 0f);
			float num6 = (0f - (num5 + num3 + ((num3 > 0f && num4 > 0f) ? (10f * u) : 0f) + num4)) / 2f;
			if (LeadIcon != null)
			{
				hudCanvas?.Icon(LeadIcon, num6 + 12f * u, y, 24f * u, 24f * u, colour);
				num6 += num5;
			}
			if (num3 > 0f)
			{
				Color colour2 = (game.Usable ? UIKitColors.Faded(UIKitColors.Cockpit, 0.62f) : DisabledColour);
				float x = num6 + num3 / 2f;
				if (KeyBox)
				{
					hudCanvas?.Frame(x, y, num3, num2, 8f * u, colour2);
				}
				else
				{
					hudCanvas?.Rect(x, y + num2 / 2f - 0.5f * u, num3, u, colour2);
					hudCanvas?.Rect(x, y - num2 / 2f + 0.5f * u, num3, u, colour2);
					hudCanvas?.Rect(num6 + 0.5f * u, y, u, num2, colour2);
					hudCanvas?.Rect(num6 + num3 - 0.5f * u, y, u, num2, colour2);
				}
				hudCanvas?.Text(_key, x, y, TextPx - 2f, game.Usable ? KeyColour : DisabledColour, HudAlign.Centre, bold: true);
				num6 += num3 + 10f * u;
			}
			if (num4 > 0f)
			{
				hudCanvas?.Text(_text, num6, y, TextPx, colour);
			}
			result = y;
			float progress = game.Progress;
			if (progress >= 0f)
			{
				float num7 = Ease.Clamp01(progress);
				if (ProgressStyle == InteractionProgress.Underline && num4 > 0f)
				{
					float y2 = y - TextPx * 0.62f * u;
					hudCanvas?.Rect(num6 + num4 / 2f, y2, num4, 2f * u, UIKitColors.Faded(RingColour, 0.2f));
					if (num7 > 0f)
					{
						hudCanvas?.Rect(num6 + num4 * num7 / 2f, y2, num4 * num7, 2f * u, RingColour);
					}
				}
				else
				{
					float num8 = 160f * u;
					hudCanvas?.Rect(0f, y - 22f * u, num8, 3f * u, UIKitColors.Shade);
					if (num7 > 0f)
					{
						hudCanvas?.Rect((0f - num8) / 2f + num8 * num7 / 2f, y - 22f * u, num8 * num7, 3f * u, RingColour);
					}
				}
			}
			y -= 32f * u;
			if (_extra.Length > 0)
			{
				hudCanvas?.Text(_extra, 0f, y, num, UIKitColors.Faded(colour, 0.7f), HudAlign.Centre);
				result = y;
				y -= (num + 8f) * u;
			}
		}
		if (game.MessageVisible && (_message.Length > 0 || game.MessageProgress >= 0f))
		{
			if (!float.IsNaN(_messageStart))
			{
				y = _messageStart;
			}
			Color colour3 = game.MessageStyle switch
			{
				InteractionStyle.Scan => ScanColour,
				InteractionStyle.ScanAlarm => AlarmColour,
				InteractionStyle.Warning => DisabledColour,
				_ => TextColour,
			};
			if (_message.Length > 0)
			{
				hudCanvas?.Text(_message, 0f, y, TextPx - 2f, colour3, HudAlign.Centre);
				result = y;
				y -= (TextPx + 2f) * u;
			}
			float num9 = 240f * u;
			if (game.MessageProgress >= 0f)
			{
				float num10 = Ease.Clamp01(game.MessageProgress);
				result = y;
				hudCanvas?.Rect(0f, y, num9, 3f * u, UIKitColors.Faded(colour3, 0.2f));
				if (num10 > 0f)
				{
					hudCanvas?.Rect((0f - num9) / 2f + num9 * num10 / 2f, y, num9 * num10, 3f * u, colour3);
				}
				y -= 12f * u;
			}
			GameScan scan = UIKit.Scan;
			bool flag = scan.Active && scan.PlayersMax > 1;
			if (flag)
			{
				InteractionStyle messageStyle = game.MessageStyle;
				bool flag2 = ((messageStyle == InteractionStyle.Scan || messageStyle == InteractionStyle.ScanAlarm) ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				float num11 = (float)(-(scan.PlayersMax - 1)) * 20f * u / 2f;
				result = y;
				for (int i = 0; i < scan.PlayersMax; i++)
				{
					float x2 = num11 + (float)i * 20f * u;
					if (i < scan.PlayersIn)
					{
						hudCanvas?.Plate(x2, y, 14f * u, 8f * u, 2f * u, colour3);
					}
					else
					{
						hudCanvas?.Frame(x2, y, 14f * u, 8f * u, 2f * u, UIKitColors.Faded(colour3, 0.45f));
					}
				}
				y -= 16f * u;
			}
			y -= 6f * u;
		}
		if (ShowPickups)
		{
			GamePickups pickups = UIKit.Pickups;
			int num12 = 0;
			while (num12 < pickups.Count)
			{
				hudCanvas?.Text(pickups.Text(num12), 0f, y, num, UIKitColors.Faded(UIKitColors.Cockpit, 0.62f), HudAlign.Centre);
				result = y;
				num12++;
				y -= (num + 6f) * u;
			}
		}
		return result;
	}
}
