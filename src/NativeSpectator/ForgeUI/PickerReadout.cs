using System;

namespace ForgeUI;

public readonly struct PickerReadout
{
	public string Label { get; }

	public string Value { get; }

	public string Unit { get; }

	public float Fill { get; }

	public bool Endless { get; }

	public PickerReadout(string label, string value, string unit = "", float fill = 0f)
	{
		Label = label ?? "";
		Value = value ?? "";
		Unit = unit ?? "";
		Fill = Math.Clamp(fill, 0f, 1f);
		Endless = false;
	}

	private PickerReadout(string label)
	{
		Label = label ?? "";
		Value = (Unit = "");
		Fill = 1f;
		Endless = true;
	}

	public static PickerReadout Unlimited(string label)
	{
		return new PickerReadout(label);
	}
}
