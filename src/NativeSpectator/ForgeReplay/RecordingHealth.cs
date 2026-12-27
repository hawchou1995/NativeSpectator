using System;
using System.Collections.Generic;
using System.Linq;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class RecordingHealth
{
	internal const double HitchMs = 100.0;

	internal const int HitchKept = 16;

	internal static readonly double[] Edges = new double[8]
	{
		8.0,
		12.0,
		17.0,
		25.0,
		34.0,
		50.0,
		100.0,
		double.MaxValue
	};

	internal int LostSamples;

	internal int LostEvents;

	internal int HookFailures;

	internal int MaxQueue;

	internal int Hitches;

	internal readonly int[] Bins = new int[8];

	internal readonly List<(uint TimeMs, uint FrameMs)> HitchList = new List<(uint, uint)>();

	internal const int MaxBytes = 460;

	internal int Frames => Bins.Sum();

	internal void Frame(uint nowMs, double frameMs)
	{
		int i;
		for (i = 0; frameMs >= Edges[i]; i++)
		{
		}
		Bins[i]++;
		if (!(frameMs < 100.0))
		{
			Hitches++;
			if (HitchList.Count < 16)
			{
				HitchList.Add((nowMs, (uint)Math.Min(frameMs, 4294967295.0)));
			}
		}
	}

	internal double Percentile(double share)
	{
		int frames = Frames;
		int num = 0;
		if (frames == 0)
		{
			return 0.0;
		}
		for (int i = 0; i < Bins.Length; i++)
		{
			num += Bins[i];
			if ((double)num >= share * (double)frames)
			{
				if (i >= Bins.Length - 1)
				{
					return 100.0;
				}
				return Edges[i];
			}
		}
		return 100.0;
	}

	internal void Write(byte[] bytes, ref int at)
	{
		Compact.WriteVar(bytes, ref at, (ulong)LostSamples);
		Compact.WriteVar(bytes, ref at, (ulong)LostEvents);
		Compact.WriteVar(bytes, ref at, (ulong)HookFailures);
		Compact.WriteVar(bytes, ref at, (ulong)MaxQueue);
		int[] bins = Bins;
		foreach (int num in bins)
		{
			Compact.WriteVar(bytes, ref at, (ulong)num);
		}
		Compact.WriteVar(bytes, ref at, (ulong)Hitches);
		Compact.WriteVar(bytes, ref at, (ulong)HitchList.Count);
		foreach (var (num2, num3) in HitchList)
		{
			Compact.WriteVar(bytes, ref at, num2);
			Compact.WriteVar(bytes, ref at, num3);
		}
	}

	internal static RecordingHealth Read(byte[] data, ref int at)
	{
		RecordingHealth recordingHealth = new RecordingHealth
		{
			LostSamples = Int(data, ref at),
			LostEvents = Int(data, ref at),
			HookFailures = Int(data, ref at),
			MaxQueue = Int(data, ref at)
		};
		for (int i = 0; i < recordingHealth.Bins.Length; i++)
		{
			recordingHealth.Bins[i] = Int(data, ref at);
		}
		recordingHealth.Hitches = Int(data, ref at);
		int num = Int(data, ref at);
		if (num > 16)
		{
			throw new FormatException("The footer lists " + num + " frame hitches.");
		}
		for (int j = 0; j < num; j++)
		{
			recordingHealth.HitchList.Add(checked(((uint)Compact.ReadVar(data, ref at), (uint)Compact.ReadVar(data, ref at))));
		}
		return recordingHealth;
		static int Int(byte[] d, ref int a)
		{
			return checked((int)Compact.ReadVar(d, ref a));
		}
	}
}
