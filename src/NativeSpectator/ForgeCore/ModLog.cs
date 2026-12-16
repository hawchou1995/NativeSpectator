using System;
using System.Collections.Generic;

namespace ForgeCore;

public sealed class ModLog
{
	private readonly Action<string> _sink;

	private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);

	private readonly HashSet<string> _keys = new HashSet<string>(StringComparer.Ordinal);

	public string ModId { get; }

	internal ModLog(string modId, Action<string> sink)
	{
		ModId = modId;
		_sink = sink;
	}

	public void Error(string message)
	{
		Write(message);
	}

	public void Error(string code, string detail)
	{
		Write(code + ": " + detail);
	}

	public void ErrorOnce(string code, string detail)
	{
		ErrorOnce(code + ": " + detail);
	}

	public void ErrorOnce(string message)
	{
		lock (_seen)
		{
			if (!_seen.Add(message))
			{
				return;
			}
		}
		Write(message);
	}

	public void RaiseEach(Action? handlers, string code, string what)
	{
		if (handlers == null)
		{
			return;
		}
		Delegate[] invocationList = handlers.GetInvocationList();
		foreach (Delegate @delegate in invocationList)
		{
			try
			{
				((Action)@delegate)();
			}
			catch (Exception error)
			{
				Failed(code, what, error);
			}
		}
	}

	public void RaiseEach<T>(Action<T>? handlers, T arg, string code, string what)
	{
		if (handlers == null)
		{
			return;
		}
		Delegate[] invocationList = handlers.GetInvocationList();
		foreach (Delegate @delegate in invocationList)
		{
			try
			{
				((Action<T>)@delegate)(arg);
			}
			catch (Exception error)
			{
				Failed(code, what, error);
			}
		}
	}

	public void RaiseEach<T1, T2>(Action<T1, T2>? handlers, T1 arg1, T2 arg2, string code, string what)
	{
		if (handlers == null)
		{
			return;
		}
		Delegate[] invocationList = handlers.GetInvocationList();
		foreach (Delegate @delegate in invocationList)
		{
			try
			{
				((Action<T1, T2>)@delegate)(arg1, arg2);
			}
			catch (Exception error)
			{
				Failed(code, what, error);
			}
		}
	}

	public void RaiseEach<T1, T2, T3>(Action<T1, T2, T3>? handlers, T1 arg1, T2 arg2, T3 arg3, string code, string what)
	{
		if (handlers == null)
		{
			return;
		}
		Delegate[] invocationList = handlers.GetInvocationList();
		foreach (Delegate @delegate in invocationList)
		{
			try
			{
				((Action<T1, T2, T3>)@delegate)(arg1, arg2, arg3);
			}
			catch (Exception error)
			{
				Failed(code, what, error);
			}
		}
	}

	private void Failed(string code, string what, Exception error)
	{
		ErrorOnce(code, "A " + what + " handler failed: " + error);
	}

	internal bool FirstReport(string key)
	{
		lock (_keys)
		{
			return _keys.Add(key);
		}
	}

	private void Write(string message)
	{
		try
		{
			_sink(message);
		}
		catch (Exception ex)
		{
			Console.Error.WriteLine(ModId + ": " + message + " (log sink failed: " + ex?.ToString() + ")");
		}
	}
}
