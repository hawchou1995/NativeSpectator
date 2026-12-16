namespace ForgeReplay;

internal readonly record struct StateKey(ushort Kind, ulong Key, int Track = 0, byte Anchor = 0)
{
	public static implicit operator StateKey((ushort Kind, ulong Key) key)
	{
		return new StateKey(key.Kind, key.Key, 0, 0);
	}

	internal void Deconstruct(out ushort kind, out ulong key)
	{
		kind = Kind;
		key = Key;
	}
}
