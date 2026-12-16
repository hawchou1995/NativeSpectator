using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Threading;

namespace ForgeCore;

public static class StartupOperationTiming
{
	public enum Operation
	{
		MethodResolution,
		PatchInstallation,
		Declaration
	}

	public readonly struct Measurement : IDisposable
	{
		private readonly Operation _operation;

		private readonly long _started;

		internal Measurement(Operation operation)
		{
			_operation = operation;
			_started = Stopwatch.GetTimestamp();
		}

		public void Dispose()
		{
			Finish(_operation, _started);
		}
	}

	internal readonly struct Snapshot
	{
		private readonly long[] _ticks;

		private readonly long[] _calls;

		private readonly Dictionary<MethodBase, int> _patched;

		internal Snapshot(long[] ticks, long[] calls, Dictionary<MethodBase, int> patched)
		{
			_ticks = ticks;
			_calls = calls;
			_patched = patched;
		}

		internal string Since(Snapshot before)
		{
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < Names.Length; i++)
			{
				stringBuilder.Append(' ').Append(Names[i]).Append("Ms=")
					.Append(((double)(_ticks[i] - before._ticks[i]) * 1000.0 / (double)Stopwatch.Frequency).ToString("F3", CultureInfo.InvariantCulture))
					.Append(' ')
					.Append(Names[i])
					.Append("Calls=")
					.Append((_calls[i] - before._calls[i]).ToString(CultureInfo.InvariantCulture));
			}
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			foreach (KeyValuePair<MethodBase, int> item in _patched)
			{
				item.Deconstruct(out var key, out var value);
				MethodBase key2 = key;
				int num5 = value;
				int value2;
				int num6 = num5 - (before._patched.TryGetValue(key2, out value2) ? value2 : 0);
				if (num6 != 0)
				{
					num += num6;
					num2++;
					if (num5 > 1)
					{
						num3++;
					}
					if (num5 > num4)
					{
						num4 = num5;
					}
				}
			}
			stringBuilder.Append(" patchCalls=").Append(num).Append(" patchTargets=")
				.Append(num2)
				.Append(" patchTargetsRepeated=")
				.Append(num3)
				.Append(" patchTargetMostCalls=")
				.Append(num4);
			return stringBuilder.ToString();
		}
	}

	private static readonly string[] Names = new string[3] { "methodResolution", "patchInstallation", "declaration" };

	private static readonly long[] Ticks = new long[Names.Length];

	private static readonly long[] Calls = new long[Names.Length];

	private static readonly Dictionary<MethodBase, int> Patched = new Dictionary<MethodBase, int>();

	internal static void CountPatch(MethodBase target)
	{
		lock (Patched)
		{
			Patched[target] = ((!Patched.TryGetValue(target, out var value)) ? 1 : (value + 1));
		}
	}

	public static Measurement Measure(Operation operation)
	{
		return new Measurement(operation);
	}

	private static void Finish(Operation operation, long started)
	{
		Interlocked.Add(ref Ticks[(int)operation], Stopwatch.GetTimestamp() - started);
		Interlocked.Increment(ref Calls[(int)operation]);
	}

	internal static Snapshot Read()
	{
		long[] array = new long[Names.Length];
		long[] array2 = new long[Names.Length];
		for (int i = 0; i < Names.Length; i++)
		{
			array[i] = Interlocked.Read(ref Ticks[i]);
			array2[i] = Interlocked.Read(ref Calls[i]);
		}
		lock (Patched)
		{
			return new Snapshot(array, array2, new Dictionary<MethodBase, int>(Patched));
		}
	}
}
