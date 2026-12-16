using System;
using System.Collections.Generic;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class ChatSkin
{
	private struct TextWas
	{
		internal TextMeshPro Text;

		internal TMP_FontAsset Font;

		internal Material Material;

		internal float Size;

		internal FontStyles Style;

		internal Color Colour;

		internal bool Coloured;

		internal bool Fitted;

		internal Vector2 SizeDelta;

		internal Vector3 Position;

		internal TextOverflowModes Overflow;

		internal bool Wrapping;
	}

	private struct LineWas
	{
		internal PUI_GameEventLog_Item Item;

		internal Color In;

		internal Color Out;

		internal Color Event;

		internal Color Alert;

		internal Color Positive;
	}

	private struct AlphaWas
	{
		internal TextMeshPro Text;

		internal Renderer Renderer;

		internal GameObject Object;

		internal float Game;

		internal float Wrote;
	}

	private static readonly System.Collections.Generic.Dictionary<IntPtr, TextWas> Texts = new System.Collections.Generic.Dictionary<IntPtr, TextWas>();

	private static readonly System.Collections.Generic.Dictionary<IntPtr, LineWas> Lines = new System.Collections.Generic.Dictionary<IntPtr, LineWas>();

	private static readonly System.Collections.Generic.Dictionary<IntPtr, Color> Senders = new System.Collections.Generic.Dictionary<IntPtr, Color>();

	private static readonly System.Collections.Generic.Dictionary<IntPtr, Renderer> Off = new System.Collections.Generic.Dictionary<IntPtr, Renderer>();

	private static readonly System.Collections.Generic.List<AlphaWas> Alphas = new System.Collections.Generic.List<AlphaWas>();

	private static PUI_GameEventLog? _log;

	private static string? _caretWas;

	private static ChatLook? _look;

	internal static bool On => _look != null;

	internal static void Apply(PUI_GameEventLog log, ChatLook look, float scale, float right)
	{
		if (_log != null && (_log.WasCollected || _log.Pointer != log.Pointer))
		{
			Restore();
		}
		_log = log;
		_look = look;
		float line = ((log.m_logItemHeight > 0f) ? log.m_logItemHeight : 20f);
		foreach (SpriteRenderer componentsInChild in log.GetComponentsInChildren<SpriteRenderer>(includeInactive: true))
		{
			TurnOff(componentsInChild);
		}
		TextMeshPro txtHelp = log.m_txtHelp;
		if (txtHelp != null && !txtHelp.WasCollected)
		{
			TurnOff(txtHelp.renderer);
		}
		Skin(log.m_txtInput, Size(look.InputPx, scale, line), look.Input, bold: true, null);
		Il2CppSystem.Collections.Generic.List<PUI_GameEventLog_Item> logItems = log.m_logItems;
		if (logItems != null)
		{
			for (int i = 0; i < logItems.Count; i++)
			{
				PUI_GameEventLog_Item pUI_GameEventLog_Item = logItems[i];
				if (pUI_GameEventLog_Item == null || pUI_GameEventLog_Item.WasCollected)
				{
					continue;
				}
				TextMeshPro text = pUI_GameEventLog_Item.m_text;
				Skin(text, Size(look.TextPx, scale, line), null, bold: false, right);
				Recolour(pUI_GameEventLog_Item, look);
				if (text != null && !text.WasCollected)
				{
					Track(text);
					if (look.Stripe > 0f)
					{
						Senders[pUI_GameEventLog_Item.Pointer] = Sender(text.text);
					}
				}
			}
		}
		if (_caretWas == null)
		{
			_caretWas = log.m_blinkSuffix;
		}
		string text2 = "<color=#" + ColorUtility.ToHtmlStringRGB(look.Caret) + ">|</color>";
		if (log.m_blinkSuffix != text2)
		{
			log.m_blinkSuffix = text2;
		}
	}

	private static Color Sender(string? text)
	{
		int num = text?.IndexOf("<color=#", StringComparison.OrdinalIgnoreCase) ?? (-1);
		if (num >= 0 && num + "<color=#".Length + 6 <= text.Length && ColorUtility.TryParseHtmlString("#" + text.Substring(num + "<color=#".Length, 6), out var color))
		{
			return color;
		}
		return Color.white;
	}

	internal static Color SenderOf(PUI_GameEventLog_Item item)
	{
		if (!Senders.TryGetValue(item.Pointer, out var value))
		{
			return Color.white;
		}
		return value;
	}

	private static void TurnOff(Renderer? renderer)
	{
		if (!(renderer == null) && !renderer.WasCollected && renderer.enabled)
		{
			renderer.enabled = false;
			Off[renderer.Pointer] = renderer;
		}
	}

	private static float Size(float px, float scale, float line)
	{
		return ChatDockMath.TextSize(Hud.FontSize, px, scale, line);
	}

	private static void Skin(TextMeshPro? text, float size, Color? colour, bool bold, float? right)
	{
		if (text == null || text.WasCollected)
		{
			return;
		}
		IntPtr pointer = text.Pointer;
		if (!Texts.TryGetValue(pointer, out var value))
		{
			TextWas textWas = default(TextWas);
			textWas.Text = text;
			textWas.Font = text.font;
			textWas.Material = text.fontSharedMaterial;
			textWas.Size = text.fontSize;
			textWas.Style = text.fontStyle;
			textWas.Colour = text.color;
			textWas.Coloured = colour.HasValue;
			value = textWas;
			Texts[pointer] = value;
		}
		UIKitFonts.Set set = Hud.Faces(_look?.Font ?? UIKitFont.Tech);
		TMP_FontAsset tMP_FontAsset = ((set == null) ? Hud.GameFace : (bold ? set.Bold : set.Regular));
		if (tMP_FontAsset != null && text.font != tMP_FontAsset)
		{
			text.font = tMP_FontAsset;
			text.fontSharedMaterial = ((set != null) ? tMP_FontAsset.material : (Hud.GameMaterial ?? tMP_FontAsset.material));
		}
		if (text.fontStyle != 0)
		{
			text.fontStyle = FontStyles.Normal;
		}
		if (size > 0f && Math.Abs(text.fontSize - size) > 0.01f)
		{
			text.fontSize = size;
		}
		if (colour.HasValue)
		{
			Color valueOrDefault = colour.GetValueOrDefault();
			Color color = text.color;
			if (color.r != valueOrDefault.r || color.g != valueOrDefault.g || color.b != valueOrDefault.b)
			{
				text.color = new Color(valueOrDefault.r, valueOrDefault.g, valueOrDefault.b, color.a * valueOrDefault.a);
			}
		}
		if (right.HasValue)
		{
			float valueOrDefault2 = right.GetValueOrDefault();
			Fit(text, pointer, ref value, valueOrDefault2);
		}
	}

	private static void Fit(TextMeshPro text, IntPtr key, ref TextWas was, float right)
	{
		if (text.horizontalAlignment != HorizontalAlignmentOptions.Left)
		{
			return;
		}
		RectTransform rectTransform = text.rectTransform;
		Rect rect = rectTransform.rect;
		if (!ChatDock.ToHud(rectTransform.TransformPoint(new Vector3(rect.XMin(), 0f, 0f)), out var x, out var y) || !ChatDock.ToHud(rectTransform.TransformPoint(new Vector3(rect.XMin() + 100f, 0f, 0f)), out var x2, out y))
		{
			return;
		}
		float num = x2 - x;
		if (num < 0.01f)
		{
			return;
		}
		float num2 = Math.Max(0f, (right - x) * 100f / num);
		if (!(Math.Abs(rect.Width() - num2) < 0.5f) || text.overflowMode != TextOverflowModes.Ellipsis || text.enableWordWrapping)
		{
			if (!was.Fitted)
			{
				was.Fitted = true;
				was.SizeDelta = rectTransform.sizeDelta;
				was.Position = rectTransform.localPosition;
				was.Overflow = text.overflowMode;
				was.Wrapping = text.enableWordWrapping;
				Texts[key] = was;
			}
			float num3 = num2 - rect.Width();
			rectTransform.sizeDelta += new Vector2(num3, 0f);
			rectTransform.localPosition += rectTransform.localRotation * new Vector3(rectTransform.pivot.x * num3 * rectTransform.localScale.x, 0f, 0f);
			if (text.overflowMode != TextOverflowModes.Ellipsis)
			{
				text.overflowMode = TextOverflowModes.Ellipsis;
			}
			if (text.enableWordWrapping)
			{
				text.enableWordWrapping = false;
			}
		}
	}

	private static void Track(TextMeshPro text)
	{
		IntPtr pointer = text.Pointer;
		for (int i = 0; i < Alphas.Count; i++)
		{
			if (Alphas[i].Text.Pointer == pointer)
			{
				return;
			}
		}
		float a = text.color.a;
		Alphas.Add(new AlphaWas
		{
			Text = text,
			Renderer = text.renderer,
			Object = text.gameObject,
			Game = a,
			Wrote = a
		});
	}

	internal static float Fade(float factor)
	{
		float num = 0f;
		for (int num2 = Alphas.Count - 1; num2 >= 0; num2--)
		{
			AlphaWas value = Alphas[num2];
			TextMeshPro text = value.Text;
			if (text == null || text.WasCollected)
			{
				Alphas.RemoveAt(num2);
			}
			else
			{
				Color color = text.color;
				if (Math.Abs(color.a - value.Wrote) > 0.0001f)
				{
					value.Game = color.a;
				}
				float num3 = value.Game * factor;
				if (Math.Abs(color.a - num3) > 0.0001f)
				{
					text.color = new Color(color.r, color.g, color.b, num3);
				}
				value.Wrote = num3;
				Alphas[num2] = value;
				if (num3 > num && value.Renderer != null && !value.Renderer.WasCollected && value.Renderer.enabled && value.Object.activeInHierarchy)
				{
					num = num3;
				}
			}
		}
		return num;
	}

	private static void Recolour(PUI_GameEventLog_Item item, ChatLook look)
	{
		IntPtr pointer = item.Pointer;
		if (!Lines.ContainsKey(pointer))
		{
			LineWas lineWas = default(LineWas);
			lineWas.Item = item;
			lineWas.In = item.m_colorChatMsgIn;
			lineWas.Out = item.m_colorChatMsgOut;
			lineWas.Event = item.m_colorGameEvent;
			lineWas.Alert = item.m_colorAlert;
			lineWas.Positive = item.m_colorPositivePop;
			LineWas value = lineWas;
			Lines[pointer] = value;
			Color color = (item.m_colorPositivePop = look.Text);
			Color color3 = (item.m_colorGameEvent = color);
			Color colorChatMsgIn = (item.m_colorChatMsgOut = color3);
			item.m_colorChatMsgIn = colorChatMsgIn;
			item.m_colorAlert = look.Alert;
			TextMeshPro text2 = item.m_text;
			if (!(text2 == null) && !text2.WasCollected)
			{
				Color color5 = text2.color;
				Color color6 = (Same(color5, value.Alert) ? look.Alert : look.Text);
				text2.color = new Color(color6.r, color6.g, color6.b, color5.a);
			}
		}
	}

	private static bool Same(Color a, Color b)
	{
		if (Math.Abs(a.r - b.r) < 0.01f && Math.Abs(a.g - b.g) < 0.01f)
		{
			return Math.Abs(a.b - b.b) < 0.01f;
		}
		return false;
	}

	internal static void Restore()
	{
		if (_look == null && Texts.Count == 0 && Off.Count == 0 && Lines.Count == 0 && Alphas.Count == 0)
		{
			return;
		}
		Fade(1f);
		Alphas.Clear();
		foreach (Renderer value in Off.Values)
		{
			if (value != null && !value.WasCollected)
			{
				value.enabled = true;
			}
		}
		Off.Clear();
		foreach (LineWas value2 in Lines.Values)
		{
			PUI_GameEventLog_Item item = value2.Item;
			if (!(item == null) && !item.WasCollected)
			{
				TextMeshPro text = item.m_text;
				if (text != null && !text.WasCollected)
				{
					Color color = text.color;
					Color color2 = (Same(color, item.m_colorAlert) ? value2.Alert : value2.In);
					text.color = new Color(color2.r, color2.g, color2.b, color.a);
				}
				item.m_colorChatMsgIn = value2.In;
				item.m_colorChatMsgOut = value2.Out;
				item.m_colorGameEvent = value2.Event;
				item.m_colorAlert = value2.Alert;
				item.m_colorPositivePop = value2.Positive;
			}
		}
		Lines.Clear();
		Senders.Clear();
		foreach (TextWas value3 in Texts.Values)
		{
			TextMeshPro text2 = value3.Text;
			if (!(text2 == null) && !text2.WasCollected)
			{
				text2.font = value3.Font;
				text2.fontSharedMaterial = value3.Material;
				text2.fontSize = value3.Size;
				text2.fontStyle = value3.Style;
				if (value3.Fitted)
				{
					RectTransform rectTransform = text2.rectTransform;
					rectTransform.sizeDelta = value3.SizeDelta;
					rectTransform.localPosition = value3.Position;
					text2.overflowMode = value3.Overflow;
					text2.enableWordWrapping = value3.Wrapping;
				}
				if (value3.Coloured)
				{
					Color color3 = text2.color;
					text2.color = new Color(value3.Colour.r, value3.Colour.g, value3.Colour.b, color3.a);
				}
			}
		}
		Texts.Clear();
		if (_log != null && !_log.WasCollected && _caretWas != null)
		{
			_log.m_blinkSuffix = _caretWas;
		}
		_caretWas = null;
		_log = null;
		_look = null;
	}
}
