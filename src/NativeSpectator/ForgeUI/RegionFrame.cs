namespace ForgeUI;

internal readonly struct RegionFrame
{
	public float X { get; }

	public float Y { get; }

	public int FlowX { get; }

	public int FlowY { get; }

	public float Limit { get; }

	public RegionFrame(float x, float y, int flowX, int flowY, float limit)
	{
		X = x;
		Y = y;
		FlowX = flowX;
		FlowY = flowY;
		Limit = limit;
	}
}
