using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace ForgeCore;

public readonly struct HookScope : IDisposable
{
	private readonly HookSection section;

	private readonly long started;

	private readonly long allocated;

	private readonly long completedTicks;

	private readonly long completedBytes;

	private readonly bool active;

	internal HookScope(HookSection section, long started, long allocated, long completedTicks, long completedBytes)
	{
		this.section = section;
		this.started = started;
		this.allocated = allocated;
		this.completedTicks = completedTicks;
		this.completedBytes = completedBytes;
		active = true;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void Dispose()
	{
		if (active && HookCounters.Enabled)
		{
			HookCounters.Record(section, Stopwatch.GetTimestamp() - started, GC.GetAllocatedBytesForCurrentThread() - allocated, completedTicks, completedBytes);
		}
	}
}
