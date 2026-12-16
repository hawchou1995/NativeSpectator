using UnityEngine;

namespace ForgeUI;

public sealed class ScreenPowerOn
{
	private const string BuiltIn = "ForgeUI.PowerOn";

	private readonly PowerOnSpec _spec;

	private ScreenPanels? _panels;

	private bool _made;

	private bool _visible;

	public string Id { get; }

	public int Priority => _spec.Priority;

	public PowerOnTimeline Timeline => _spec.Timeline;

	internal ScreenPowerOn(string id, PowerOnSpec spec)
	{
		Id = id;
		_spec = spec;
	}

	public bool Warm()
	{
		return Panels()?.Warm() ?? false;
	}

	public void Fade(float alpha)
	{
		if (alpha <= 0f)
		{
			Hide();
			return;
		}
		ScreenPanels screenPanels = Panels();
		if (screenPanels != null)
		{
			_visible = true;
			for (int i = 0; i < screenPanels.PanelCount; i++)
			{
				screenPanels.Panel(i, on: false, default(Vector4), 0f);
			}
			screenPanels.Seams(0f);
			screenPanels.Fade(alpha);
		}
	}

	public bool PowerOn(float s)
	{
		PowerOnTimeline timeline = _spec.Timeline;
		if (timeline.IsAssembled(s))
		{
			Hide();
			return true;
		}
		ScreenPanels screenPanels = Panels();
		if (screenPanels == null)
		{
			return false;
		}
		_visible = true;
		screenPanels.Fade(0f);
		for (int i = 0; i < screenPanels.PanelCount; i++)
		{
			if (timeline.Plain(i, s))
			{
				screenPanels.Panel(i, on: false, default(Vector4), 0f);
				continue;
			}
			float num = (timeline.Black(i, s) ? 1f : 0f);
			screenPanels.Panel(i, on: true, new Vector4(timeline.Shift(i, s), num, 1f, timeline.Seed(i)), num);
		}
		screenPanels.Seams(timeline.SeamAlpha(s));
		return false;
	}

	public void PowerDown(float d)
	{
		PowerOnTimeline timeline = _spec.Timeline;
		if (d >= timeline.DownSeconds)
		{
			Hide();
			return;
		}
		ScreenPanels screenPanels = Panels();
		if (screenPanels == null)
		{
			return;
		}
		_visible = true;
		screenPanels.Fade(0f);
		float num = timeline.DownAlpha(d);
		for (int i = 0; i < screenPanels.PanelCount; i++)
		{
			float num2 = timeline.DownShift(i, d);
			if (num2 <= 0f)
			{
				screenPanels.Panel(i, on: false, default(Vector4), 0f);
				continue;
			}
			float num3 = timeline.DownBlack(i, d);
			screenPanels.Panel(i, on: true, new Vector4(num2, num3, num, timeline.Seed(i)), num3 * num);
		}
		screenPanels.Seams((d > 0f) ? num : 0f);
	}

	public void Hide()
	{
		if (_visible)
		{
			_visible = false;
			_panels?.Hide();
		}
	}

	private ScreenPanels? Panels()
	{
		if (_made)
		{
			return _panels;
		}
		_made = true;
		Shader shader = _spec.Shader ?? UIKit.LoadShader("ForgeUI.PowerOn", PowerOnShaderBytes.Read, "Assets/ForgeUIPowerOn.shader");
		_panels = new ScreenPanels(Id, new ScreenPanelsSpec
		{
			Panels = _spec.Panels,
			Seams = _spec.Seams,
			Shader = shader,
			Colours = new(string, Color)[4]
			{
				("_Tint", _spec.Tint),
				("_ChannelLeft", _spec.ChannelLeft),
				("_ChannelMiddle", _spec.ChannelMiddle),
				("_ChannelRight", _spec.ChannelRight)
			}
		}, _spec.Priority);
		return _panels;
	}
}
