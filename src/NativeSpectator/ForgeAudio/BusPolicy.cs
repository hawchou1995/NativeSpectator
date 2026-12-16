using System;

namespace ForgeAudio;

internal static class BusPolicy
{
	internal const float ReplaceFade = 0.06f;

	internal static int Evict(ReadOnlySpan<BusMember> holders, int seats, int incomingPriority, float incomingAudibility, Span<int> victims)
	{
		int num = holders.Length - seats + 1;
		if (num <= 0)
		{
			return 0;
		}
		for (int i = 0; i < holders.Length; i++)
		{
			victims[i] = i;
		}
		for (int j = 1; j < holders.Length; j++)
		{
			int num2 = victims[j];
			int num3 = j - 1;
			while (num3 >= 0 && Weaker(holders[num2], holders[victims[num3]]))
			{
				victims[num3 + 1] = victims[num3];
				num3--;
			}
			victims[num3 + 1] = num2;
		}
		for (int k = 0; k < num; k++)
		{
			BusMember busMember = holders[victims[k]];
			if (busMember.Priority > incomingPriority || (busMember.Priority == incomingPriority && incomingAudibility < busMember.Audibility * 0.5f))
			{
				return -1;
			}
		}
		return num;
	}

	internal static bool Weaker(BusMember a, BusMember b)
	{
		if (a.Priority == b.Priority)
		{
			if (a.Audibility == b.Audibility)
			{
				return a.Started < b.Started;
			}
			return a.Audibility < b.Audibility;
		}
		return a.Priority < b.Priority;
	}
}
