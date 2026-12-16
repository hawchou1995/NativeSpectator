using System;
using ForgeVisual;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class ScreenStatus
{
	private sealed class Borrow
	{
		internal readonly TextMeshPro Text;

		private FieldReceipt<Vector2> _size;

		private FieldReceipt<bool> _wrap;

		private FieldReceipt<bool> _autoSize;

		private FieldReceipt<TextOverflowModes> _overflow;

		private FieldReceipt<Color> _color;

		private readonly string _originalText;

		private string _lastText;

		private bool _textWritten;

		private bool _textLost;

		internal Borrow(TextMeshPro text)
		{
			Text = text;
			_originalText = (_lastText = text.text);
			_size = new FieldReceipt<Vector2>(text.rectTransform.sizeDelta, (Vector2 a, Vector2 b) => a.x.Equals(b.x) && a.y.Equals(b.y));
			_wrap = new FieldReceipt<bool>(text.enableWordWrapping);
			_autoSize = new FieldReceipt<bool>(text.enableAutoSizing);
			_overflow = new FieldReceipt<TextOverflowModes>(text.overflowMode);
			_color = new FieldReceipt<Color>(text.color);
		}

		internal bool OwnsCurrent()
		{
			if (Text == null || Text.WasCollected)
			{
				return false;
			}
			if (!string.Equals(Text.text, _lastText, StringComparison.Ordinal))
			{
				_textLost = true;
			}
			return !_textLost;
		}

		internal void AcceptNativeUpdate()
		{
			if (!(Text == null) && !Text.WasCollected && !_textLost)
			{
				_lastText = Text.text;
			}
		}

		internal void Apply(string line, float available, Color? color)
		{
			if (!OwnsCurrent() || (color.HasValue && !_color.Accepts(Text.color)))
			{
				throw new ScreenTextLostException();
			}
			if (_wrap.Accepts(Text.enableWordWrapping))
			{
				Text.enableWordWrapping = false;
				_wrap.Written(Text.enableWordWrapping);
			}
			if (_autoSize.Accepts(Text.enableAutoSizing))
			{
				Text.enableAutoSizing = false;
				_autoSize.Written(Text.enableAutoSizing);
			}
			if (_size.Accepts(Text.rectTransform.sizeDelta))
			{
				Text.rectTransform.sizeDelta = new Vector2(Width(Text.GetPreferredValues(line).x, available), Text.rectTransform.sizeDelta.y);
				_size.Written(Text.rectTransform.sizeDelta);
			}
			if (_overflow.Accepts(Text.overflowMode))
			{
				Text.overflowMode = TextOverflowModes.Truncate;
				_overflow.Written(Text.overflowMode);
			}
		}

		internal void Capture(string line, Color? color)
		{
			_lastText = line;
			_textWritten = true;
			if (color.HasValue && Text.color.Equals(color.Value))
			{
				_color.Written(Text.color);
			}
		}

		internal void Restore()
		{
			if (!(Text == null) && !Text.WasCollected)
			{
				if (OwnsCurrent() && _textWritten)
				{
					Text.SetText(_originalText);
				}
				if (_color.Release(Text.color))
				{
					Text.color = _color.Original;
				}
				if (_size.Release(Text.rectTransform.sizeDelta))
				{
					Text.rectTransform.sizeDelta = _size.Original;
				}
				if (_wrap.Release(Text.enableWordWrapping))
				{
					Text.enableWordWrapping = _wrap.Original;
				}
				if (_autoSize.Release(Text.enableAutoSizing))
				{
					Text.enableAutoSizing = _autoSize.Original;
				}
				if (_overflow.Release(Text.overflowMode))
				{
					Text.overflowMode = _overflow.Original;
				}
			}
		}
	}

	private Borrow? _held;

	public bool Holding => _held != null;

	public static bool LayerPresent => GuiManager.Current?.m_playerLayer?.m_playerStatus != null;

	public static bool TextPresent => GuiManager.Current?.m_playerLayer?.m_playerStatus?.m_shieldText != null;

	public void Write(bool visible, double value, string? line, Color? color)
	{
		PUI_LocalPlayerStatus pUI_LocalPlayerStatus = GuiManager.Current?.m_playerLayer?.m_playerStatus ?? throw new InvalidOperationException("The local player status is unavailable.");
		if (_held != null && _held.Text == pUI_LocalPlayerStatus.m_shieldText && !_held.OwnsCurrent())
		{
			_held.Restore();
			_held = null;
			throw new ScreenTextLostException();
		}
		if (_held != null && (_held.Text != pUI_LocalPlayerStatus.m_shieldText || !visible || line == null))
		{
			_held.Restore();
			_held = null;
		}
		if (pUI_LocalPlayerStatus.m_shieldUIParent != null)
		{
			pUI_LocalPlayerStatus.m_shieldUIParent.SetActive(visible);
		}
		if (!visible)
		{
			return;
		}
		pUI_LocalPlayerStatus.UpdateShield((float)value);
		if (line == null)
		{
			return;
		}
		TextMeshPro shieldText = pUI_LocalPlayerStatus.m_shieldText;
		if (!(shieldText == null))
		{
			if (_held != null && _held.Text != shieldText)
			{
				_held.Restore();
				_held = null;
			}
			else
			{
				_held?.AcceptNativeUpdate();
			}
			if (_held == null)
			{
				_held = new Borrow(shieldText);
			}
			_held.Apply(line, Available(pUI_LocalPlayerStatus), color);
			ScreenTextWrite.Set(shieldText, line, color);
			_held.Capture(line, color);
		}
	}

	public bool Retext(string line)
	{
		Borrow held = _held;
		if (held == null)
		{
			return false;
		}
		PUI_LocalPlayerStatus pUI_LocalPlayerStatus = GuiManager.Current?.m_playerLayer?.m_playerStatus;
		if (pUI_LocalPlayerStatus?.m_shieldText != held.Text || !held.OwnsCurrent())
		{
			held.Restore();
			_held = null;
			return false;
		}
		held.Apply(line, Available(pUI_LocalPlayerStatus), null);
		ScreenTextWrite.Set(held.Text, line, null);
		held.Capture(line, null);
		return true;
	}

	public string? ReadText()
	{
		Borrow held = _held;
		if (held == null)
		{
			return null;
		}
		PUI_LocalPlayerStatus pUI_LocalPlayerStatus = GuiManager.Current?.m_playerLayer?.m_playerStatus;
		if (!(pUI_LocalPlayerStatus?.m_shieldText != held.Text) && held.OwnsCurrent())
		{
			return pUI_LocalPlayerStatus.m_shieldText.text;
		}
		return null;
	}

	public void Release()
	{
		_held?.Restore();
		_held = null;
	}

	private static float Available(PUI_LocalPlayerStatus status)
	{
		return (status.m_shieldUIParent?.GetComponent<RectTransform>()?.sizeDelta.x).GetValueOrDefault();
	}

	private static float Width(float preferredWidth, float availableWidth)
	{
		float num = MathF.Ceiling(preferredWidth);
		if (!(availableWidth > 0f))
		{
			return num;
		}
		return MathF.Min(num, availableWidth);
	}
}
