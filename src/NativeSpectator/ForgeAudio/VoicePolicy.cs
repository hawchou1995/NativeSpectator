using System;

namespace ForgeAudio;

internal static class VoicePolicy
{
	internal const int Capacity = 64;

	internal const int LogicalCapacity = 256;

	internal static bool CanSteal(VoiceRank incoming, VoiceRank current, double now)
	{
		if (now - current.Started >= 0.1)
		{
			if (incoming.Priority <= current.Priority)
			{
				if (incoming.Priority == current.Priority)
				{
					return incoming.Audibility > current.Audibility + 0.05f;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static bool Less(VoiceRank a, VoiceRank b)
	{
		if (a.Priority >= b.Priority)
		{
			if (a.Priority == b.Priority)
			{
				if (!(a.Audibility < b.Audibility))
				{
					if (a.Audibility == b.Audibility)
					{
						return a.Started < b.Started;
					}
					return false;
				}
				return true;
			}
			return false;
		}
		return true;
	}

	internal static int Select(ReadOnlySpan<VoiceRank?> active, VoiceRank incoming, double now)
	{
		Span<int> span = stackalloc int[4];
		span.Clear();
		for (int i = 0; i < active.Length; i++)
		{
			VoiceRank? voiceRank = active[i];
			if (!voiceRank.HasValue)
			{
				return i;
			}
			span[(int)voiceRank.GetValueOrDefault().Group]++;
		}
		bool flag = span[(int)incoming.Group] < Reserved(incoming.Group);
		int num = -1;
		int num2 = -1;
		for (int j = 0; j < active.Length; j++)
		{
			VoiceRank value = active[j].Value;
			if (value.Group == incoming.Group || span[(int)value.Group] > Reserved(value.Group))
			{
				if (flag && value.Group != incoming.Group && now - value.Started >= 0.1 && (num2 < 0 || Less(value, active[num2].Value)))
				{
					num2 = j;
				}
				if (CanSteal(incoming, value, now) && (num < 0 || Less(value, active[num].Value)))
				{
					num = j;
				}
			}
		}
		if (num2 < 0)
		{
			return num;
		}
		return num2;
	}

	internal static int Reserved(VoiceGroup group)
	{
		if (group != 0)
		{
			return 8;
		}
		return 0;
	}

	internal static VoiceGroup Group(AudioCategory category, bool loop, int priority)
	{
		if (category == AudioCategory.Voice)
		{
			return VoiceGroup.Dialogue;
		}
		VoiceGroup result;
		if (priority >= 200)
		{
			result = VoiceGroup.Warning;
		}
		else
		{
			bool flag = loop;
			if (flag)
			{
				bool flag2 = ((category == AudioCategory.Ambience || category == AudioCategory.Music) ? true : false);
				flag = flag2;
			}
			result = (flag ? VoiceGroup.EnvironmentLoop : VoiceGroup.General);
		}
		return result;
	}
}
