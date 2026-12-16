using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace ForgeCore;

public sealed class StartupTiming : IDisposable
{
	private readonly Action<string> _report;

	private readonly string _plugin;

	private readonly string _scope;

	private readonly DateTime _startedUtc = DateTime.UtcNow;

	private readonly Stopwatch _clock = Stopwatch.StartNew();

	private readonly List<string> _phases = new List<string>();

	private readonly StartupOperationTiming.Snapshot _operations = StartupOperationTiming.Read();

	private double _previous;

	private string _phase = "host";

	private string _result = "failed";

	private bool _disposed;

	public StartupTiming(string plugin, Action<string> report, string scope = "load")
	{
		_plugin = plugin;
		_report = report ?? throw new ArgumentNullException("report");
		_scope = scope;
	}

	public void Mark(string phase)
	{
		double totalMilliseconds = _clock.Elapsed.TotalMilliseconds;
		_phases.Add(_phase + "Ms=" + (totalMilliseconds - _previous).ToString("F3", CultureInfo.InvariantCulture));
		_previous = totalMilliseconds;
		_phase = phase;
	}

	public void Complete(string result = "loaded")
	{
		_result = result;
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		Mark("end");
		_clock.Stop();
		string text = "startup.timing plugin=" + _plugin + " result=" + _result + " scope=" + _scope + " startedUtc=" + _startedUtc.ToString("O", CultureInfo.InvariantCulture) + " endedUtc=" + DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture) + " elapsedMs=" + _previous.ToString("F3", CultureInfo.InvariantCulture) + " " + string.Join(" ", _phases) + StartupOperationTiming.Read().Since(_operations);
		try
		{
			_report(text);
		}
		catch (Exception ex)
		{
			Console.Error.WriteLine(text + " (startup.timing sink failed: " + ex?.ToString() + ")");
		}
	}
}
