using System;

namespace ForgeVisual;

public readonly struct WearBone
{
	public string Model { get; }

	public BodyBone Body { get; }

	public bool Worn { get; }

	public BodyMeasure Scale { get; }

	public WearBone(string model, BodyBone body, bool worn = true, BodyMeasure scale = BodyMeasure.ShoulderSpan)
	{
		Model = model ?? throw new ArgumentNullException("model");
		Body = body;
		Worn = worn;
		Scale = scale;
	}
}
