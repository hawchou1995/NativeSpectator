using System;
using System.Reflection;
using AK;
using UnityEngine;

namespace ForgeAudio;

internal static class ReservedEvents
{
	private const uint Capacity = 4096u;

	private const uint FirstCandidate = 4037017600u;

	private static readonly Action<uint, IntPtr, Vector3, bool>[] Handlers = new Action<uint, IntPtr, Vector3, bool>[4096];

	private static readonly bool[] Failed = new bool[4096];

	private static readonly string[] Owners = new string[4096];

	private static uint _first;

	private static uint _count;

	private static bool _disabled;

	internal static uint Reserve(string modId, Action<uint, IntPtr, Vector3, bool> handler)
	{
		string text = null;
		if (!AudioKit.ValidIdentity(modId))
		{
			text = "invalid mod ID";
		}
		else if (handler == null)
		{
			text = "no handler";
		}
		if (text != null)
		{
			AudioLog.Report(AudioError.InvalidOptions, (modId ?? "?") + ": game event reservation refused (" + text + ").");
			return 0u;
		}
		if (!AudioKit.OnMainThread)
		{
			AudioLog.Report(AudioError.WrongThread, modId + ": game events must be reserved on the Unity main thread.");
			return 0u;
		}
		if (_first == 0 && !_disabled)
		{
			_first = FreeRange();
		}
		if (!_disabled)
		{
			Plugin.InstallHooks(HookGroup.Reserved);
		}
		if (_disabled)
		{
			return 0u;
		}
		if (_count == 4096)
		{
			AudioLog.Report(AudioError.InvalidOptions, modId + ": all " + 4096u + " reserved game events are taken.");
			return 0u;
		}
		Handlers[_count] = handler;
		Owners[_count] = modId;
		return _first + _count++;
	}

	private static uint FreeRange()
	{
		try
		{
			PropertyInfo[] properties = typeof(EVENTS).GetProperties(BindingFlags.Static | BindingFlags.Public);
			for (uint num = 4037017600u; num < 4294963199u; num += 4096)
			{
				bool flag = true;
				PropertyInfo[] array = properties;
				foreach (PropertyInfo propertyInfo in array)
				{
					if (propertyInfo.PropertyType == typeof(uint) && propertyInfo.GetValue(null) is uint num2 && num2 - num < 4096)
					{
						flag = false;
						break;
					}
				}
				if (flag)
				{
					return num;
				}
			}
			Disable("no free range of event IDs");
		}
		catch (Exception ex)
		{
			Disable("the game's event list cannot be read: " + ex);
		}
		return 0u;
	}

	internal static void Disable(string reason)
	{
		if (!_disabled)
		{
			_disabled = true;
			AudioLog.Report(AudioError.EnvironmentUnavailable, "Game events cannot be reserved (" + reason + "); the game's sounds stay.");
		}
	}

	internal static bool Holds(uint id)
	{
		return id - _first < _count;
	}

	internal static bool Taken(uint id, IntPtr soundPlayer, Vector3 position, bool positioned)
	{
		uint num = id - _first;
		if (num >= _count)
		{
			return false;
		}
		try
		{
			Handlers[num](id, soundPlayer, position, positioned);
		}
		catch (Exception ex)
		{
			if (!Failed[num])
			{
				AudioLog.Report(AudioError.CallbackFailed, Owners[num] + ": reserved game event handler failed (" + ex?.ToString() + ").");
			}
			Failed[num] = true;
		}
		return true;
	}
}
