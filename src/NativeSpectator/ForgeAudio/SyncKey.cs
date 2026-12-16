using ForgeCore;

namespace ForgeAudio;

internal static class SyncKey
{
	internal static ulong Of(string name)
	{
		ulong num = 14695981039346656037uL;
		for (int i = 0; i < name.Length; i++)
		{
			char c = char.ToLowerInvariant(name[i]);
			num = Fnv.Mix64(Fnv.Mix64(num, (byte)c), (byte)((int)c >> 8));
		}
		if (num != 0L)
		{
			return num;
		}
		return 1uL;
	}
}
