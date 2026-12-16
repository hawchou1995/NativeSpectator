using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace ForgeCore;

public static class HookCounters
{
	private static readonly int Count = Enum.GetValues(typeof(HookSection)).Length;

	private static readonly long[] Calls = new long[Count];

	private static readonly long[] Ticks = new long[Count];

	private static readonly long[] Bytes = new long[Count];

	private static readonly long[] MaxTicks = new long[Count];

	private static readonly long[] MaxBytes = new long[Count];

	private static readonly long[] SelfTicks = new long[Count];

	private static readonly long[] SelfBytes = new long[Count];

	private static readonly long[] MaxSelfTicks = new long[Count];

	private static readonly long[] MaxSelfBytes = new long[Count];

	private static volatile bool _enabled;

	private static int _ownerThread;

	[ThreadStatic]
	private static long _completedTicks;

	[ThreadStatic]
	private static long _completedBytes;

	public static bool Enabled
	{
		get
		{
			return _enabled;
		}
		set
		{
			if (value)
			{
				_ownerThread = Environment.CurrentManagedThreadId;
			}
			_enabled = value;
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static HookScope Measure(HookSection section)
	{
		if (!Enabled || Environment.CurrentManagedThreadId != _ownerThread)
		{
			return default(HookScope);
		}
		return new HookScope(section, Stopwatch.GetTimestamp(), GC.GetAllocatedBytesForCurrentThread(), _completedTicks, _completedBytes);
	}

	internal static void Record(HookSection section, long ticks, long bytes, long completedTicks, long completedBytes)
	{
		if (!_enabled)
		{
			return;
		}
		long num = Math.Max(0L, ticks - (_completedTicks - completedTicks));
		long num2 = Math.Max(0L, bytes - (_completedBytes - completedBytes));
		_completedTicks += num;
		_completedBytes += num2;
		SelfTicks[(int)section] += num;
		SelfBytes[(int)section] += num2;
		if (num > MaxSelfTicks[(int)section])
		{
			MaxSelfTicks[(int)section] = num;
		}
		if (num2 > MaxSelfBytes[(int)section])
		{
			MaxSelfBytes[(int)section] = num2;
		}
		Calls[(int)section]++;
		Ticks[(int)section] += ticks;
		if (ticks > MaxTicks[(int)section])
		{
			MaxTicks[(int)section] = ticks;
		}
		if (bytes > 0)
		{
			Bytes[(int)section] += bytes;
			if (bytes > MaxBytes[(int)section])
			{
				MaxBytes[(int)section] = bytes;
			}
		}
	}

	public static HookSample Read(HookSection section)
	{
		return new HookSample(section, Calls[(int)section], Ticks[(int)section], MaxTicks[(int)section], Bytes[(int)section], MaxBytes[(int)section]);
	}

	public static HookSample ReadExclusive(HookSection section)
	{
		return new HookSample(section, Calls[(int)section], SelfTicks[(int)section], MaxSelfTicks[(int)section], SelfBytes[(int)section], MaxSelfBytes[(int)section]);
	}

	public static void Reset()
	{
		Array.Clear(Calls);
		Array.Clear(Ticks);
		Array.Clear(Bytes);
		Array.Clear(MaxTicks);
		Array.Clear(MaxBytes);
		Array.Clear(SelfTicks);
		Array.Clear(SelfBytes);
		Array.Clear(MaxSelfTicks);
		Array.Clear(MaxSelfBytes);
	}
}
