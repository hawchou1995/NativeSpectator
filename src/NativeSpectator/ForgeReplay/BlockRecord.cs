namespace ForgeReplay;

internal static class BlockRecord
{
	internal const byte FullTurn = 1;

	internal const byte Event = 2;

	internal const byte SameTurn = 3;

	internal const byte Turn = 4;

	internal static ulong Packed(byte[] bytes)
	{
		ulong num = 0uL;
		for (int i = 0; i < 6; i++)
		{
			num |= (ulong)bytes[i] << 8 * i;
		}
		return num;
	}

	internal static void Unpack(ulong packed, byte[] bytes)
	{
		for (int i = 0; i < 6; i++)
		{
			bytes[i] = (byte)(packed >> 8 * i);
		}
	}

	internal static long Field(ulong packed, int k)
	{
		return (long)((packed >> 2 + 15 * k) & 0x7FFF);
	}
}
