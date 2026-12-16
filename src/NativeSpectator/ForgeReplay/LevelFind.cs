using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using LevelGeneration;
using UnityEngine;

namespace ForgeReplay;

internal static class LevelFind
{
	internal static T[] All<T>() where T : Component
	{
		Il2CppArrayBase<T> il2CppArrayBase = UnityEngine.Object.FindObjectsOfType<T>();
		LG_LevelBuilder current = LG_LevelBuilder.Current;
		LG_Floor lG_Floor = ((current == null || current.WasCollected) ? null : current.m_currentFloor);
		if (lG_Floor == null || lG_Floor.WasCollected)
		{
			return il2CppArrayBase;
		}
		Il2CppArrayBase<T> componentsInChildren = lG_Floor.transform.GetComponentsInChildren<T>(includeInactive: true);
		if (componentsInChildren.Length == 0)
		{
			return il2CppArrayBase;
		}
		List<T> list = new List<T>(componentsInChildren.Length + il2CppArrayBase.Length);
		HashSet<IntPtr> hashSet = new HashSet<IntPtr>(componentsInChildren.Length + il2CppArrayBase.Length);
		foreach (T item in componentsInChildren)
		{
			if (item != null && !item.WasCollected && hashSet.Add(item.Pointer))
			{
				list.Add(item);
			}
		}
		foreach (T item2 in il2CppArrayBase)
		{
			if (item2 != null && !item2.WasCollected && hashSet.Add(item2.Pointer))
			{
				list.Add(item2);
			}
		}
		return list.ToArray();
	}
}
