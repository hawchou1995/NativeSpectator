namespace ForgeAudio;

internal sealed class SpaceDefinition
{
	internal float Near = 2f;

	internal float Far = 30f;

	internal DistanceCurve Curve = new DistanceCurve();

	internal float Blend = 1f;

	internal float Spread;

	internal float Doppler;

	internal bool Cull = true;

	internal float Attenuation(float distance)
	{
		float num = Curve.Evaluate(distance, Near, Far, Cull);
		if (Cull && distance >= Far)
		{
			return 0f;
		}
		return 1f + (num - 1f) * Blend;
	}
}
