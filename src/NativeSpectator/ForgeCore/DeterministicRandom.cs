namespace ForgeCore;

public static class DeterministicRandom
{
	public static ulong Mix(ulong left, ulong right)
	{
		long num = (long)left * -7046029254386353131L + (long)right * -4658895280553007687L;
		long num2 = (num ^ (num >>> 30)) * -4658895280553007687L;
		long num3 = (num2 ^ (num2 >>> 27)) * -7723592293110705685L;
		return (ulong)num3 ^ ((ulong)num3 >> 31);
	}

	public static double Unit(ulong hash)
	{
		return (double)(hash >> 11) / 9007199254740992.0;
	}

	public static double Unit(ulong left, ulong right)
	{
		return Unit(Mix(left, right));
	}
}
