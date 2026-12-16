using System;

namespace ForgeUI;

public sealed class UISlider : UIControl
{
	private readonly Func<float> _get;

	private readonly Action<float> _set;

	private readonly Func<float, string>? _format;

	public float Min { get; }

	public float Max { get; }

	public float Step { get; }

	public float Value => SliderMath.Snap(_get(), Min, Max, Step);

	internal override bool Drags => true;

	public UISlider(string label, float min, float max, float step, Func<float> get, Action<float> set, Func<float, string>? format = null)
		: base(label)
	{
		if (!float.IsFinite(min) || !float.IsFinite(max) || !(min < max))
		{
			throw new ArgumentException("a slider needs a finite min below its max", "max");
		}
		if (!float.IsFinite(step) || step < 0f || step > max - min)
		{
			throw new ArgumentOutOfRangeException("step", step, "the step is outside 0 to the range");
		}
		Min = min;
		Max = max;
		Step = step;
		_get = get ?? throw new ArgumentNullException("get");
		_set = set ?? throw new ArgumentNullException("set");
		_format = format;
	}

	public void SetValue(float value)
	{
		float num = SliderMath.Snap(value, Min, Max, Step);
		if (num != Value)
		{
			_set(num);
		}
	}

	public void Nudge(int steps)
	{
		SetValue(SliderMath.Nudge(Value, steps, Min, Max, Step));
	}

	public void SetFraction(float fraction)
	{
		SetValue(SliderMath.ValueAtFraction(fraction, Min, Max, Step));
	}

	public string Text(float value)
	{
		return _format?.Invoke(value) ?? SliderMath.Text(value, Step);
	}

	internal override bool Press(float fraction)
	{
		float value = Value;
		SetFraction(fraction);
		return Value != value;
	}

	internal override bool Move(int steps)
	{
		float value = Value;
		Nudge(steps);
		return Value != value;
	}
}
