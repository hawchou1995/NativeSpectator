namespace ForgeVisual;

public sealed class OutlineHandle
{
	internal readonly int Slot;

	internal readonly int Generation;

	public bool Active => OutlineDraw.Holds(this);

	internal OutlineHandle(int slot, int generation)
	{
		Slot = slot;
		Generation = generation;
	}

	public void Remove()
	{
		OutlineDraw.Release(this);
	}
}
