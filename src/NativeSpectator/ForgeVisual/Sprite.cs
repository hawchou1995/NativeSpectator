namespace ForgeVisual;

public readonly struct Sprite
{
	internal readonly int Slot;

	internal readonly int Generation;

	internal readonly DecalRing? Ring;

	public static readonly Sprite None = new Sprite(-1, 0, null);

	public bool Alive
	{
		get
		{
			if (Slot >= 0)
			{
				return SpritePool.IsCurrent(this);
			}
			return false;
		}
	}

	internal Sprite(int slot, int generation, DecalRing? ring)
	{
		Slot = slot;
		Generation = generation;
		Ring = ring;
	}
}
