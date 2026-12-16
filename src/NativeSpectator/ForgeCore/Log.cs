using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ForgeCore;

public static class Log
{
	private static readonly Dictionary<string, ModLog> Logs = new Dictionary<string, ModLog>(StringComparer.Ordinal);

	public static bool Developer { get; internal set; }

	public static bool DevelopmentInstalled { get; internal set; }

	internal static Func<string, Action<string>> Sinks { get; set; } = delegate(string id)
	{
		string id2 = id;
		return delegate(string message)
		{
			Console.Error.WriteLine("[Error: " + id2 + "] " + message);
		};
	};

	public static string Num(double value)
	{
		return value.ToString("0.##", CultureInfo.InvariantCulture);
	}

	public static string Pos(float x, float y, float z)
	{
		return "(" + x.ToString("0.00", CultureInfo.InvariantCulture) + ", " + y.ToString("0.00", CultureInfo.InvariantCulture) + ", " + z.ToString("0.00", CultureInfo.InvariantCulture) + ")";
	}

	public static ModLog For(string modId)
	{
		if (string.IsNullOrWhiteSpace(modId))
		{
			throw new ArgumentException("Name the mod (its plugin GUID).", "modId");
		}
		lock (Logs)
		{
			if (Logs.TryGetValue(modId, out ModLog value))
			{
				return value;
			}
			value = new ModLog(modId, Sinks(modId));
			Logs.Add(modId, value);
			return value;
		}
	}

	public static string Pos(Vector3 position)
	{
		return Pos(position.x, position.y, position.z);
	}
}
