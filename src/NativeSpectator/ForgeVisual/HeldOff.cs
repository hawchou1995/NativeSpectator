using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

internal static class HeldOff
{
	private static readonly Dictionary<IntPtr, (Renderer Renderer, int Owners, bool Was)> Held = new Dictionary<IntPtr, (Renderer, int, bool)>();

	internal static void Hold(Renderer renderer)
	{
		IntPtr pointer = renderer.Pointer;
		Held[pointer] = (Held.TryGetValue(pointer, out (Renderer, int, bool) value) ? (renderer, value.Item2 + 1, value.Item3) : (renderer, 1, renderer.forceRenderingOff));
		renderer.forceRenderingOff = true;
	}

	internal static void HoldAll(Component? root, List<Renderer> into, bool meshesOnly = false)
	{
		if (root == null || root.WasCollected)
		{
			return;
		}
		foreach (Renderer componentsInChild in root.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (!meshesOnly || Models.IsMesh(componentsInChild))
			{
				Hold(componentsInChild);
				into.Add(componentsInChild);
			}
		}
	}

	internal static void Release(Renderer renderer)
	{
		if (renderer.WasCollected)
		{
			return;
		}
		IntPtr pointer = renderer.Pointer;
		if (!Held.TryGetValue(pointer, out (Renderer, int, bool) value))
		{
			return;
		}
		if (value.Item2 > 1)
		{
			Held[pointer] = (renderer, value.Item2 - 1, value.Item3);
			return;
		}
		Held.Remove(pointer);
		if (renderer != null)
		{
			renderer.forceRenderingOff = value.Item3;
		}
	}

	internal static void ReleaseAll(List<Renderer> held)
	{
		foreach (Renderer item in held)
		{
			Release(item);
		}
		held.Clear();
	}

	internal static bool IsOff(Renderer renderer)
	{
		if (!Held.TryGetValue(renderer.Pointer, out (Renderer, int, bool) value))
		{
			return renderer.forceRenderingOff;
		}
		return value.Item3;
	}

	internal static void SetUnder(Renderer renderer, bool off)
	{
		IntPtr pointer = renderer.Pointer;
		if (Held.TryGetValue(pointer, out (Renderer, int, bool) value))
		{
			Held[pointer] = (value.Item1, value.Item2, off);
		}
		else
		{
			renderer.forceRenderingOff = off;
		}
	}

	internal static void Forget()
	{
		foreach (var value in Held.Values)
		{
			if (value.Renderer != null && !value.Renderer.WasCollected)
			{
				value.Renderer.forceRenderingOff = value.Was;
			}
		}
		Held.Clear();
	}
}
