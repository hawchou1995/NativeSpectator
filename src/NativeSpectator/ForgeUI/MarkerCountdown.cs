using System;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal sealed class MarkerCountdown
{
	private readonly Vector3 _position;

	private readonly UIText _name;

	private readonly UITexts _texts;

	private readonly float _arriveAt;

	private readonly string _accentHex;

	private string _namePart = "";

	private int _version = -1;

	private decimal _shownTenth = -1m;

	private bool _shownUrgent;

	internal float Remaining => Math.Max(0f, _arriveAt - Frame.GameTime);

	internal bool Changed
	{
		get
		{
			if (!(Countdown.Tenth(Remaining) != _shownTenth) && Countdown.Urgent(Remaining) == _shownUrgent)
			{
				return _version != UITexts.Version;
			}
			return true;
		}
	}

	internal MarkerCountdown(Vector3 position, UIText name, UITexts texts, float arriveAt, Color accent)
	{
		_position = position;
		_name = name;
		_texts = texts;
		_arriveAt = arriveAt;
		_accentHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(accent, Color.white, 0.3f));
	}

	internal string Label()
	{
		float remaining = Remaining;
		if (_version != UITexts.Version)
		{
			_version = UITexts.Version;
			_namePart = Countdown.NamePart(_name.In(_texts));
		}
		_shownTenth = Countdown.Tenth(remaining);
		_shownUrgent = Countdown.Urgent(remaining);
		return Countdown.Label(_namePart, remaining, _accentHex, UIKit.Kit.Text("countdown.seconds", Countdown.Digits(remaining)));
	}

	internal Vector3 Anchor(bool beside, float gap)
	{
		Camera camera = HudScreen.WorldCamera();
		if (!beside || camera == null)
		{
			return _position + Vector3.up * 1.7f;
		}
		Transform transform = camera.transform;
		Vector3 position = transform.position;
		Vector3 forward = transform.forward;
		var (x, y, z) = Countdown.Beside(position.x, position.y, position.z, forward.x, forward.z, _position.x, _position.y, _position.z, gap);
		return new Vector3(x, y, z);
	}
}
