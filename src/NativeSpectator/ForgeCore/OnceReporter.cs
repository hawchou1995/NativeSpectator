using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForgeCore;

public sealed class OnceReporter
{
	private readonly Action<string>? _sink;

	private readonly Dictionary<string, long> _counts = new Dictionary<string, long>(StringComparer.Ordinal);

	private readonly object _gate = new object();

	public OnceReporter(Action<string> sink)
	{
		_sink = sink ?? throw new ArgumentNullException("sink");
	}

	public OnceReporter()
	{
	}

	public bool Report(string key, string message)
	{
		long count = Tick(key);
		if (!Reports(count))
		{
			return false;
		}
		Write(count, message);
		return true;
	}

	public bool Report<TState>(string key, TState state, Func<TState, string> message)
	{
		long count = Tick(key);
		if (!Reports(count))
		{
			return false;
		}
		Write(count, message(state));
		return true;
	}

	public bool ShouldReport(string key)
	{
		return Reports(Tick(key));
	}

	private long Tick(string key)
	{
		lock (_gate)
		{
			_counts.TryGetValue(key, out var value);
			return _counts[key] = value + 1;
		}
	}

	private void Write(long count, string message)
	{
		if (_sink == null)
		{
			throw new InvalidOperationException("This OnceReporter has no output target; use ShouldReport.");
		}
		_sink((count == 1) ? message : (message + " (" + count.ToString(CultureInfo.InvariantCulture) + " times)"));
	}

	public long Count(string key)
	{
		lock (_gate)
		{
			long value;
			return _counts.TryGetValue(key, out value) ? value : 0;
		}
	}

	public void Reset()
	{
		lock (_gate)
		{
			_counts.Clear();
		}
	}

	private static bool Reports(long count)
	{
		if (count <= 0)
		{
			return false;
		}
		while (count % 10 == 0L)
		{
			count /= 10;
		}
		return count == 1;
	}
}
