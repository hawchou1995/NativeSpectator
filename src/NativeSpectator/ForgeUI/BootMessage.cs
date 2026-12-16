using System;
using System.Globalization;

namespace ForgeUI;

internal sealed class BootMessage
{
	public const int Capacity = 192;

	private const string Glyphs = "#%$&@*/\\<>=+0123456789ABCDEFXZ";

	private const int Variants = 3;

	private static readonly string[] Percents = MakePercents();

	public readonly BootMessageItem[] Items = new BootMessageItem[192];

	private string[] _checks = Array.Empty<string>();

	private string[][] _typed = Array.Empty<string[]>();

	private string[][] _messageDecode = Array.Empty<string[]>();

	private string[][] _headerDecode = Array.Empty<string[]>();

	private string[][] _downDecode = Array.Empty<string[]>();

	private string _message = "";

	private string _ok = "";

	private string _stall = "";

	private string _downWord = "";

	private float _oy;

	private float _lineY = float.NaN;

	private float _roomWidth = float.NaN;

	private float _roomHeight = float.NaN;

	public BootMessageBeats Beats { get; }

	public BootMessageLook Look { get; }

	public int Count { get; private set; }

	public float Width { get; private set; }

	public float Height { get; private set; }

	public Func<string, float, float>? Measure { get; set; }

	private float MaxDrop => (Beats.ChecksGone - Beats.ChecksFade) * 40f;

	public float LineY
	{
		get
		{
			if (!float.IsNaN(_lineY))
			{
				return _lineY;
			}
			float num = Look.LineY;
			HudBox? keepout = Look.Keepout;
			if (keepout.HasValue)
			{
				HudBox valueOrDefault = keepout.GetValueOrDefault();
				HudBox hudBox = Extent(num);
				HudBox hudBox2 = new HudBox(hudBox.Left, hudBox.Bottom + Look.OriginRise, hudBox.Right, hudBox.Top + Look.OriginRise);
				if (hudBox2.Overlaps(valueOrDefault))
				{
					num += valueOrDefault.Top + Look.KeepoutGap - hudBox2.Bottom;
				}
			}
			return _lineY = num;
		}
	}

	public BootMessage(BootMessageBeats beats, BootMessageLook look)
	{
		Beats = beats ?? throw new ArgumentNullException("beats");
		Look = look ?? throw new ArgumentNullException("look");
		if (beats.FillTimes.Length < 2 || beats.FillTimes.Length != beats.FillValues.Length)
		{
			throw new ArgumentException("the bar needs at least two fill keys, as many times as values", "beats");
		}
		if (look.Cells < 1)
		{
			throw new ArgumentException("the bar needs a cell", "look");
		}
	}

	public static float TextWidth(string text, float px)
	{
		float num = 0f;
		foreach (char c in text)
		{
			num += ((c >= '⺀') ? px : (px * 0.6f));
		}
		return num;
	}

	private float W(string text, float px)
	{
		if (text.Length != 0)
		{
			return Measure?.Invoke(text, px) ?? TextWidth(text, px);
		}
		return 0f;
	}

	public void Prepare(BootMessageWords words)
	{
		if (words == null)
		{
			throw new ArgumentNullException("words");
		}
		_message = words.Message ?? "";
		_ok = words.Ok ?? "";
		_stall = words.Stall ?? "";
		int num = Math.Min(words.Checks.Length, Beats.CheckStarts.Length);
		_checks = new string[num];
		_typed = new string[num][];
		for (int i = 0; i < num; i++)
		{
			string text = (_checks[i] = words.Checks[i] ?? "");
			string[] array = new string[text.Length + 1];
			for (int j = 0; j <= text.Length; j++)
			{
				array[j] = text.Substring(0, j);
			}
			_typed[i] = array;
		}
		_messageDecode = Decodings(_message, 17);
		_headerDecode = Decodings(words.Header ?? "", 5);
		_downWord = words.Down ?? "";
		_downDecode = Decodings(_downWord, 29);
		_lineY = (_roomWidth = (_roomHeight = float.NaN));
	}

	public HudBox Extent(float lineY)
	{
		BootMessageLook look = Look;
		float num = look.BarWidth / 2f + 15.5f;
		float num2 = 30f;
		float num3 = ((_checks.Length != 0) ? (0f - look.CheckBase - (float)(_checks.Length - 1) * look.CheckRow - 12f - MaxDrop) : (-14f));
		if (_message.Length > 0)
		{
			float num4 = W(_message, look.MessagePx);
			float val = Math.Max(num4 / 2f * 1.35f + 18f, num4 / 2f + 40f) + 1.5f;
			float num5 = look.MessagePx * 0.75f * 1.35f + 1.5f;
			num = Math.Max(num, val);
			num2 = Math.Max(num2, look.MessageLift + num5);
			num3 = Math.Min(num3, look.MessageLift - num5);
		}
		return new HudBox(0f - num, lineY + num3, num, lineY + num2);
	}

	private static string[][] Decodings(string text, int seed)
	{
		Random random = new Random(seed);
		string[][] array = new string[text.Length + 1][];
		char[] array2 = new char[text.Length];
		for (int i = 0; i <= text.Length; i++)
		{
			array[i] = new string[3];
			for (int j = 0; j < 3; j++)
			{
				for (int k = 0; k < text.Length; k++)
				{
					array2[k] = ((k < i || char.IsWhiteSpace(text[k])) ? text[k] : "#%$&@*/\\<>=+0123456789ABCDEFXZ"[random.Next("#%$&@*/\\<>=+0123456789ABCDEFXZ".Length)]);
				}
				array[i][j] = new string(array2);
			}
		}
		return array;
	}

	private static string[] MakePercents()
	{
		string[] array = new string[101];
		for (int i = 0; i <= 100; i++)
		{
			array[i] = i.ToString("000", CultureInfo.InvariantCulture) + "%";
		}
		return array;
	}

	private static string Decoded(string[][] steps, float k, float clock, float rate)
	{
		if (steps.Length == 0)
		{
			return "";
		}
		int num = steps.Length - 1;
		int num2 = Math.Clamp((int)((float)num * Math.Clamp(k, 0f, 1f)), 0, num);
		return steps[num2][(int)(Math.Max(0f, clock) * rate) % 3];
	}

	public void Build(float boot, float down)
	{
		Count = 0;
		_oy = 0f;
		if (down >= 0f)
		{
			DownWord(down);
		}
		else if (boot >= 0f && boot < Beats.Duration)
		{
			float num = (_oy = LineY);
			Group(boot);
			_oy = num + Look.MessageLift;
			Message(boot);
		}
		if (Count <= 0)
		{
			float width = (Height = 0f);
			Width = width;
			return;
		}
		if (down >= 0f)
		{
			Width = Look.Width;
			Height = Look.Height;
			return;
		}
		if (float.IsNaN(_roomWidth))
		{
			HudBox hudBox = Extent(LineY);
			_roomWidth = Math.Max(Look.Width, 2f * Math.Max(0f - hudBox.Left, hudBox.Right));
			_roomHeight = Math.Max(Look.Height, 2f * Math.Max(0f - hudBox.Bottom, hudBox.Top));
		}
		Width = _roomWidth;
		Height = _roomHeight;
	}

	private void Group(float b)
	{
		BootMessageBeats beats = Beats;
		BootMessageLook look = Look;
		float num = (0f - look.BarWidth) / 2f;
		float num2 = look.BarWidth / 2f;
		bool flag = b < beats.BarGone;
		bool flag2 = _checks.Length != 0 && b >= beats.CheckStarts[0] && b < beats.ChecksGone;
		float num3 = ((b > beats.ChecksFade) ? (1f - Ease.Smoothstep((b - beats.ChecksFade) / Math.Max(0.0001f, beats.ChecksGone - beats.ChecksFade))) : 1f);
		float num4 = ((b > beats.ChecksFade) ? ((b - beats.ChecksFade) * 40f) : 0f);
		int num5 = 0;
		for (int i = 0; i < _checks.Length; i++)
		{
			if (b >= beats.CheckStarts[i])
			{
				num5++;
			}
		}
		if (b >= beats.HeaderStart && (flag || flag2))
		{
			float num6 = (flag ? (look.HeaderY + 12f) : (0f - look.CheckBase + 13f - num4));
			float num7 = ((flag2 && num5 > 0) ? (0f - look.CheckBase - (float)(num5 - 1) * look.CheckRow - num4 - 12f) : (-14f));
			Plate(0f, (num6 + num7) / 2f, look.BarWidth + 24f, num6 - num7, 10f, look.Backing, flag2 ? num3 : 1f);
		}
		if (flag)
		{
			Rect(0f, 0f, look.BarWidth * Ease.Smoothstep(b / Math.Max(0.0001f, beats.IgniteEnd)), 2f, look.Accent, 0.6f);
			if (b >= beats.BracketsStart)
			{
				float num8 = Ease.Smoothstep((b - beats.BracketsStart) / Math.Max(0.0001f, beats.BracketsEnd - beats.BracketsStart));
				for (int j = -1; j <= 1; j += 2)
				{
					float num9 = ((j < 0) ? (num - 14f) : (num2 + 14f));
					float num10 = (float)(-j) * 22f * num8;
					Line(num9, 26f, num9, -12f, 2.5f, look.Accent, 0.86f);
					Line(num9, 26f, num9 + num10, 26f, 2.5f, look.Accent, 0.86f);
					Line(num9, -12f, num9 + num10, -12f, 2.5f, look.Accent, 0.86f);
				}
			}
			float num11 = beats.BarFill(b);
			if (b >= beats.HeaderStart)
			{
				float k = Ease.Smoothstep((b - beats.HeaderStart) / Math.Max(0.0001f, beats.HeaderEnd - beats.HeaderStart));
				Text(Decoded(_headerDecode, k, b, 40f), num, look.HeaderY, look.HeaderPx, 0, look.Accent, 0.95f, bold: false);
				Text(Percents[Math.Clamp((int)MathF.Round(num11 * 100f), 0, 100)], num2, look.HeaderY, look.HeaderPx, 2, look.Bright, 0.95f, bold: false);
				if (b > beats.StallStart && b < beats.StallEnd && (int)(b * 12f) % 2 == 0)
				{
					Text(_stall, 0f, look.HeaderY, look.HeaderPx - 2f, 1, look.Stall, 0.9f, bold: true);
				}
			}
			if (b >= beats.BarStart)
			{
				int cells = look.Cells;
				float num12 = (look.BarWidth - look.CellGap * (float)(cells - 1)) / (float)cells;
				float num13 = num11 * (float)cells;
				float num14 = ((b >= beats.BarFull) ? (1f - (b - beats.BarFull) / Math.Max(0.0001f, beats.BarFlash)) : 0f);
				for (int l = 0; l < cells; l++)
				{
					float cx = num + (float)l * (num12 + look.CellGap) + num12 / 2f;
					if ((float)(l + 1) <= num13)
					{
						Cell(cx, 0f, num12, look.CellHeight, (num14 > 0f || ((float)(l + 1) > num13 - 1f && b < beats.BarFull)) ? look.Bright : look.Accent, 0.92f);
					}
					else if ((float)l < num13)
					{
						Cell(cx, 0f, num12, look.CellHeight, look.Bright, 0.92f * (num13 - (float)l));
					}
					else
					{
						Cell(cx, 0f, num12, look.CellHeight, look.Accent, 0.15f);
					}
				}
			}
		}
		if (!flag2)
		{
			return;
		}
		for (int m = 0; m < num5; m++)
		{
			float num15 = beats.CheckStarts[m];
			float num16 = 0f - look.CheckBase - (float)m * look.CheckRow - num4;
			string text = _checks[m];
			string[] obj = _typed[m];
			int num17 = (int)((float)text.Length * Math.Min(1f, (b - num15) / Math.Max(0.0001f, beats.CheckType)));
			string text2 = obj[Math.Clamp(num17, 0, text.Length)];
			Text(text2, num, num16, look.CheckPx, 0, look.Accent, 0.9f * num3, bold: false);
			if (num17 < text.Length)
			{
				Rect(num + W(text2, look.CheckPx) + 6f, num16, 8f, look.CheckPx * 0.85f, look.Bright, 0.85f * num3);
			}
			if (!(b < num15 + beats.CheckOk))
			{
				float num18 = W(_ok, look.CheckPx);
				Line(num + W(text, look.CheckPx) + 10f, num16, num2 - num18 - 14f, num16, 1f, look.Accent, 0.28f * num3);
				float num19 = 1f - Math.Clamp((b - num15 - beats.CheckOk) / Math.Max(0.0001f, beats.CheckStamp), 0f, 1f);
				Text(_ok, num2, num16, look.CheckPx, 2, (num19 > 0f) ? look.White : (look.Status ?? look.Accent), num3, bold: true);
				if (num19 > 0f)
				{
					float num20 = num2 - num18 - 7f;
					float num21 = num2 + 5f;
					float num22 = num16 - 11f;
					float num23 = num16 + 11f;
					Line(num20, num22, num21, num22, 2f, look.White, num19);
					Line(num21, num22, num21, num23, 2f, look.White, num19);
					Line(num21, num23, num20, num23, 2f, look.White, num19);
					Line(num20, num23, num20, num22, 2f, look.White, num19);
				}
			}
		}
	}

	private void Message(float b)
	{
		BootMessageBeats beats = Beats;
		BootMessageLook look = Look;
		if (b < beats.MessageStart || _message.Length == 0)
		{
			return;
		}
		float messagePx = look.MessagePx;
		float num = W(_message, messagePx);
		if (b < beats.MessageLock)
		{
			float num2 = Ease.Smoothstep((b - beats.MessageStart) / Math.Max(0.0001f, beats.MessageLock - beats.MessageStart));
			string text = Decoded(_messageDecode, num2, b, 60f);
			float num3 = 10f * (1f - num2);
			Text(text, 0f - num3, 0f, messagePx, 1, look.SplitLeft, 0.55f, bold: true);
			Text(text, num3, 0f, messagePx, 1, look.SplitRight, 0.55f, bold: true);
			Text(text, 0f, 0f, messagePx, 1, look.Accent, 0.95f, bold: true);
		}
		else if (b < beats.FoldStart)
		{
			float num4 = b - beats.MessageLock;
			float x = 3f * Math.Max(0f, 1f - num4 / Math.Max(0.0001f, beats.LockShake)) * (((int)(num4 * 90f) % 2 == 1) ? 1f : (-1f));
			float t = Math.Max(0f, 1f - num4 / Math.Max(0.0001f, beats.LockFlash));
			Text(_message, x, 0f, messagePx * 1.06f, 1, look.Accent, 0.2f, bold: true);
			Text(_message, x, 0f, messagePx, 1, look.Accent.Mix(look.White, t), 1f, bold: true);
			if (num4 < beats.LockBurst)
			{
				float num5 = 1f + 0.35f * Ease.Smoothstep(num4 / beats.LockBurst);
				float num6 = num / 2f * num5 + 18f;
				float num7 = messagePx * 0.75f * num5;
				float alpha = 1f - num4 / beats.LockBurst;
				Line(0f - num6, 0f - num7, num6, 0f - num7, 2.5f, look.Bright, alpha);
				Line(num6, 0f - num7, num6, num7, 2.5f, look.Bright, alpha);
				Line(num6, num7, 0f - num6, num7, 2.5f, look.Bright, alpha);
				Line(0f - num6, num7, 0f - num6, 0f - num7, 2.5f, look.Bright, alpha);
				if (num4 < 0.06f)
				{
					Line((0f - num) / 2f - 40f, (0f - messagePx) * 0.62f, num / 2f + 40f, (0f - messagePx) * 0.62f, 3f, look.White, 1f);
				}
			}
			for (int i = -1; i <= 1; i += 2)
			{
				float num8 = (float)i * (num / 2f + 26f);
				float num9 = messagePx * 0.55f;
				Line(num8, 0f - num9, num8, num9, 2.5f, look.Accent, 0.8f);
				Line(num8, num9, num8 - (float)i * 14f, num9, 2.5f, look.Accent, 0.8f);
				Line(num8, 0f - num9, num8 - (float)i * 14f, 0f - num9, 2.5f, look.Accent, 0.8f);
			}
		}
		else
		{
			float num10 = (b - beats.FoldStart) / Math.Max(0.0001f, beats.Duration - beats.FoldStart);
			if (num10 < 0.4f)
			{
				float num11 = 1f - Ease.Smoothstep(num10 / 0.4f);
				Text(_message, 0f, 0f, messagePx, 1, look.Accent, num11, bold: true);
				Rect(0f, 0f, num, 2f + 6f * (1f - num11), look.Bright, 1f);
			}
			else
			{
				float num12 = num / 2f * (1f - Ease.Smoothstep((num10 - 0.4f) / 0.5f));
				Rect(0f, 0f, 2f * num12 + 6f, 4f, look.Bright, 1f);
			}
		}
	}

	private ref BootMessageItem Next()
	{
		if (Count >= 192)
		{
			throw new InvalidOperationException("the power-on message is full");
		}
		ref BootMessageItem reference = ref Items[Count++];
		reference = default(BootMessageItem);
		return ref reference;
	}

	private void Rect(float cx, float cy, float w, float h, HudColour c, float alpha)
	{
		if (!(alpha <= 0f) && !(w <= 0f))
		{
			ref BootMessageItem reference = ref Next();
			reference.Kind = BootMessageItemKind.Rect;
			reference.X = cx;
			reference.Y = cy + _oy;
			reference.W = w;
			reference.H = h;
			reference.Colour = c.Faded(alpha);
		}
	}

	private void Cell(float cx, float cy, float w, float h, HudColour c, float alpha)
	{
		if (!(alpha <= 0f))
		{
			ref BootMessageItem reference = ref Next();
			reference.Kind = BootMessageItemKind.Cell;
			reference.X = cx;
			reference.Y = cy + _oy;
			reference.W = w;
			reference.H = h;
			reference.Colour = c.Faded(alpha);
		}
	}

	private void Plate(float cx, float cy, float w, float h, float cut, HudColour c, float alpha)
	{
		if (!(alpha <= 0f) && !(h <= 0f))
		{
			ref BootMessageItem reference = ref Next();
			reference.Kind = BootMessageItemKind.Plate;
			reference.X = cx;
			reference.Y = cy + _oy;
			reference.W = w;
			reference.H = h;
			reference.T = cut;
			reference.Colour = c.Faded(alpha);
		}
	}

	private void Line(float x0, float y0, float x1, float y1, float t, HudColour c, float alpha)
	{
		if (!(alpha <= 0f))
		{
			ref BootMessageItem reference = ref Next();
			reference.Kind = BootMessageItemKind.Line;
			reference.X = x0;
			reference.Y = y0 + _oy;
			reference.W = x1;
			reference.H = y1 + _oy;
			reference.T = t;
			reference.Colour = c.Faded(alpha);
		}
	}

	private void Text(string text, float x, float y, float px, byte align, HudColour c, float alpha, bool bold)
	{
		if (text.Length != 0 && !(alpha <= 0f))
		{
			ref BootMessageItem reference = ref Next();
			reference.Kind = BootMessageItemKind.Text;
			reference.X = x;
			reference.Y = y + _oy;
			reference.Px = px;
			reference.Align = align;
			reference.Colour = c.Faded(alpha);
			reference.Text = text;
			reference.Bold = bold;
		}
	}

	private void DownWord(float d)
	{
		BootMessageBeats beats = Beats;
		BootMessageLook look = Look;
		if (_downWord.Length != 0 && !(d < beats.DownStart) && !(d >= beats.DownEnd))
		{
			float downPx = look.DownPx;
			float num = W(_downWord, downPx);
			float num2 = Ease.Smoothstep((d - beats.DownStart) / Math.Max(0.0001f, beats.DownDecoded - beats.DownStart));
			string text = Decoded(_downDecode, num2, d, 50f);
			float num3 = d - beats.DownDecoded;
			float num4 = ((num3 > 0f && (int)(num3 * 22f) % 7 == 3) ? 0.35f : 1f);
			float num5 = num / 2f + 30f;
			float num6 = downPx * 0.72f;
			Plate(0f, 0f, 2f * num5 + 16f, 2f * num6, 10f, look.Backing, num4);
			float num7 = 7f * (1f - num2) + 2f;
			Text(text, 0f - num7, 0f, downPx, 1, look.Down.Mix(look.White, 0.25f), 0.45f * num4, bold: true);
			Text(text, num7, 0f, downPx, 1, look.Down.Mix(look.Backing, 0.5f), 0.6f * num4, bold: true);
			Text(text, 0f, 0f, downPx, 1, look.Down, num4, bold: true);
			for (int i = -1; i <= 1; i += 2)
			{
				float num8 = (float)i * num5;
				Line(num8, 0f - num6, num8, num6, 3f, look.Down, 0.9f * num4);
				Line(num8, num6, num8 - (float)i * 18f, num6, 3f, look.Down, 0.9f * num4);
				Line(num8, 0f - num6, num8 - (float)i * 18f, 0f - num6, 3f, look.Down, 0.9f * num4);
			}
		}
	}
}
