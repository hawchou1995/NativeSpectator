using System;

namespace ForgeUI;

public sealed class HudHintLine : HudWidget
{
	private const float Height = 22f;

	private HintRow? _row;

	private HintPart[] _parts = Array.Empty<HintPart>();

	private bool _dirty = true;

	private int _screenVersion;

	private int _language = -1;

	internal HudHintLine()
	{
	}

	public void Set(params HintPart[] parts)
	{
		_parts = ((parts == null) ? Array.Empty<HintPart>() : ((HintPart[])parts.Clone()));
		_dirty = true;
	}

	internal override void Build(HudElement hud)
	{
		_row = new HintRow(hud);
		_dirty = true;
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_row == null || (!_dirty && hud.ScreenVersion == _screenVersion && _language == UITexts.Version))
		{
			return;
		}
		_dirty = false;
		_language = UITexts.Version;
		_screenVersion = hud.ScreenVersion;
		_row.Set(_parts);
		if (!_row.HasParts)
		{
			_row.Hide();
			return;
		}
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		float centre = ScreenMath.Span(tuple.Y, 22f) + 11f;
		float num = _row.Place(0f, centre);
		float num2 = ((item < 0) ? 0f : ((item > 0) ? num : (num / 2f)));
		if (num2 != 0f)
		{
			_row.Place(num2, centre);
		}
	}
}
