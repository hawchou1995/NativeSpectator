using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

internal sealed class ConfirmView : HudWidget
{
	private const float Width = 520f;

	private const float TitlePx = 20f;

	private const float BodyPx = 15f;

	private const float KeyPx = 14f;

	private const float Line = 21f;

	private const float Pad = 18f;

	private readonly List<string> _lines = new List<string>();

	private HudCanvas? _canvas;

	private int _version = -1;

	private string _language = "";

	private string _title = "";

	private string _keys = "";

	private int _keyVersion = -1;

	private static int _drawnFrame = -10;

	internal static bool Drawn => Time.frameCount - _drawnFrame <= 1;

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null)
		{
			return;
		}
		ConfirmQueue<ConfirmQuestion> queue = ConfirmDialogs.Queue;
		if (!queue.Showing || HudFocus.Away || !ConfirmDialogs.InLevel)
		{
			if (_canvas.Begin())
			{
				_canvas.End();
			}
		}
		else if (_canvas.Begin())
		{
			float unit = _canvas.Unit;
			ConfirmQuestion current = queue.Current;
			if (_version != queue.Version || _language != UIKit.Language || _keyVersion != KeyAction.Version)
			{
				_version = queue.Version;
				_language = UIKit.Language;
				_keyVersion = KeyAction.Version;
				_title = current.TitleText;
				TextWrap.Lines(current.BodyText, 15f, 484f, 6, _lines);
				_keys = "[" + ConfirmDialogs.YesKey + "] " + current.YesText + "      [" + ConfirmDialogs.NoKey + "] " + current.NoText;
			}
			float num = (65f + (float)_lines.Count * 21f + 12f + 21f) * unit;
			float num2 = 520f * unit;
			float num3 = -40f * unit + num / 2f;
			_canvas.Plate(0f, num3 - num / 2f, num2, num, 10f * unit, UIKitColors.Faded(UIKitColors.Plate, 0.88f));
			_canvas.Frame(0f, num3 - num / 2f, num2, num, 10f * unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.5f));
			_canvas.Rect((0f - num2) / 2f + 3f * unit, num3 - num / 2f, 2f * unit, num - 20f * unit, UIKitColors.Accent);
			float x = (0f - num2) / 2f + 18f * unit;
			float num4 = num3 - 28.5f * unit;
			_canvas.Text(_title, x, num4, 20f, UIKitColors.Bright, HudAlign.Left, bold: true);
			num4 -= 29f * unit;
			int num5 = 0;
			while (num5 < _lines.Count)
			{
				_canvas.Text(_lines[num5], x, num4, 15f, UIKitColors.Faded(UIKitColors.Cockpit, 0.85f));
				num5++;
				num4 -= 21f * unit;
			}
			num4 -= 12f * unit;
			_canvas.Rect(0f, num4 + 15.75f * unit, num2 - 36f * unit, unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.2f));
			_canvas.Text(_keys, num2 / 2f - 18f * unit, num4, 14f, UIKitColors.Accent, HudAlign.Right, bold: true);
			_canvas.End();
			_drawnFrame = Time.frameCount;
		}
	}
}
