namespace ForgeVisual;

public readonly struct ShakeSpec
{
	public readonly float Amplitude;

	public readonly float Range;

	public readonly float Inner;

	public readonly float Seconds;

	public readonly float Frequency;

	public ShakeSpec(float amplitude, float range, float seconds = 0.7f, float frequency = 18f, float inner = 0f)
	{
		Amplitude = amplitude;
		Range = range;
		Seconds = seconds;
		Frequency = frequency;
		Inner = inner;
	}
}
