namespace ForgeVisual;

public readonly struct PoseReach
{
	public int Upper { get; }

	public int Lower { get; }

	public int End { get; }

	public PoseReach(int upper, int lower, int end)
	{
		Upper = upper;
		Lower = lower;
		End = end;
	}
}
