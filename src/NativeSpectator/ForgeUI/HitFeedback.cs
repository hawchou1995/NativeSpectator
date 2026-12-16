using System;
using UnityEngine;

namespace ForgeUI;

public sealed class HitFeedback
{
	private HitFeedbackStyle _style;

	private int _spread;

	public string Id { get; }

	public bool Active
	{
		get
		{
			return HitFeedbacks.IsOn(this);
		}
		set
		{
			HitFeedbacks.SetActive(this, value);
		}
	}

	public HitFeedbackStyle Style
	{
		get
		{
			return _style;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			string text = value.Problem();
			if (text != null)
			{
				Plugin.Error("ui-hit-feedback-style-refused", Id + ": hit feedback style refused: " + text + ".");
				return;
			}
			_style = value;
			HitFeedbacks.Restyle(this);
		}
	}

	internal HitFeedback(string id, HitFeedbackStyle style)
	{
		Id = id;
		_style = style;
	}

	public void Pulse(HitKind kind = HitKind.Hit)
	{
		if (Active)
		{
			HitFeedbacks.Pulse(kind);
		}
	}

	public void Show(float amount, HitKind kind = HitKind.Hit)
	{
		if (Active)
		{
			int num = _spread++;
			HitFeedbacks.Number(0L, amount, kind, 36f + (float)(num * 13 % 5) * 7f, 14f + (float)(num * 7 % 4) * 9f, 0f, world: false);
		}
	}

	public void ShowAt(Vector3 at, float amount, HitKind kind = HitKind.Hit)
	{
		if (Active)
		{
			HitFeedbacks.Number(0L, amount, kind, at.x, at.y, at.z, world: true);
			if (kind == HitKind.Kill)
			{
				HitFeedbacks.Killed(at);
			}
		}
	}

	public void Remove()
	{
		HitFeedbacks.Remove(this);
	}
}
