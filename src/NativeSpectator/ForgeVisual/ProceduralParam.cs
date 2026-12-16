using System;

namespace ForgeVisual;

public sealed class ProceduralParam
{
	public int Index { get; }

	public string Name { get; }

	public ProceduralLabel Label { get; }

	public string Unit { get; }

	public float Min { get; }

	public float Max { get; }

	public float Step { get; }

	public float Default { get; }

	internal ProceduralParam(int index, string name, ProceduralLabel label, string unit, float min, float max, float step, float @default)
	{
		Index = index;
		Name = name;
		Label = label;
		Unit = unit;
		Min = min;
		Max = max;
		Step = step;
		Default = @default;
	}

	public float Clamp(float value)
	{
		if (!float.IsFinite(value))
		{
			return Default;
		}
		return Math.Clamp(value, Min, Max);
	}
}
