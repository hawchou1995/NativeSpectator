using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ForgeVisual;

public static class HeavyBlast
{
	internal const string Slot = "heavy.gl.blast";

	private const string Pack = "ForgeShared";

	private const string Prefix = "ForgeShared:";

	private static readonly List<(string ModId, string Bundle, string Slots)> Copies = new List<(string, string, string)>();

	private static FxHandle? _handle;

	private static bool _loaded;

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static void Register(string modId, string bundlePath, string slotsPath)
	{
		string path = Path.GetDirectoryName(Assembly.GetCallingAssembly().Location) ?? "";
		Copies.Add((modId, Path.Combine(path, bundlePath), Path.Combine(path, slotsPath)));
	}

	internal static void Ensure(string? name)
	{
		if (name != null && name.StartsWith("ForgeShared:", StringComparison.OrdinalIgnoreCase))
		{
			Load();
		}
	}

	public static void Load()
	{
		if (_loaded || Copies.Count == 0)
		{
			return;
		}
		_loaded = true;
		foreach (var copy in Copies)
		{
			string item = copy.ModId;
			string item2 = copy.Bundle;
			string item3 = copy.Slots;
			FxSlots fxSlots = FxSlots.Load(item, "ForgeShared", item2, item3);
			if (fxSlots != FxSlots.Empty)
			{
				_handle = fxSlots.Find("heavy.gl.blast");
				break;
			}
		}
	}

	public static void Play(Vector3 at)
	{
		Load();
		if (_handle != null)
		{
			Fx.Play(_handle, at, Vector3.up);
		}
	}
}
