using System;

namespace ForgeAudio;

internal static class CategoryPolicy
{
	internal static CategoryAdmission Admit(ReadOnlySpan<BusMember> holders, int limit, int incomingPriority, float incomingAudibility, out int victim)
	{
		victim = -1;
		if (holders.Length < limit)
		{
			return CategoryAdmission.Room;
		}
		int num = 0;
		for (int i = 1; i < holders.Length; i++)
		{
			if (BusPolicy.Weaker(holders[i], holders[num]))
			{
				num = i;
			}
		}
		BusMember busMember = holders[num];
		if (incomingPriority > busMember.Priority || (incomingPriority == busMember.Priority && incomingAudibility > busMember.Audibility))
		{
			victim = num;
			return CategoryAdmission.PushOut;
		}
		return CategoryAdmission.Refuse;
	}
}
