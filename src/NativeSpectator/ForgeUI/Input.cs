using System;
using System.Collections.Generic;
using CellMenu;
using HarmonyLib;

namespace ForgeUI;

internal static class Input
{
	[PatchGroup(PatchGroup.Clicks)]
	[HarmonyPatch(typeof(CM_Item), "OnBtnPress")]
	private static class ItemPress
	{
		[HarmonyPrefix]
		private static bool Prefix(CM_Item __instance)
		{
			return Press(__instance);
		}
	}

	[PatchGroup(PatchGroup.Clicks)]
	[HarmonyPatch(typeof(CM_LobbyScrollItem), "OnBtnPress")]
	private static class ScrollItemPress
	{
		[HarmonyPrefix]
		private static bool Prefix(CM_LobbyScrollItem __instance)
		{
			return Press(__instance);
		}
	}

	[PatchGroup(PatchGroup.Clicks)]
	[HarmonyPatch(typeof(CM_InventorySlotItem), "OnBtnPress")]
	private static class SlotItemPress
	{
		[HarmonyPrefix]
		private static bool Prefix(CM_InventorySlotItem __instance)
		{
			return Press(__instance);
		}
	}

	[PatchGroup(PatchGroup.Clicks)]
	[HarmonyPatch(typeof(CM_LobbyScrollItem), "OnHoverIn")]
	private static class ScrollItemHoverIn
	{
		[HarmonyPostfix]
		private static void Postfix(CM_LobbyScrollItem __instance)
		{
			Hover(__instance, inside: true);
		}
	}

	[PatchGroup(PatchGroup.Clicks)]
	[HarmonyPatch(typeof(CM_LobbyScrollItem), "OnHoverOut")]
	private static class ScrollItemHoverOut
	{
		[HarmonyPostfix]
		private static void Postfix(CM_LobbyScrollItem __instance)
		{
			Hover(__instance, inside: false);
		}
	}

	private static readonly Dictionary<IntPtr, (CM_Item Item, Action Click, Action<bool>? Hover, int Index, int Serial)> Routes = new Dictionary<IntPtr, (CM_Item, Action, Action<bool>, int, int)>();

	private static readonly List<IntPtr> Keys = new List<IntPtr>();

	private const int SweepBudget = 8;

	private static int _sweep;

	private static int _serial;

	internal static RouteKey Route(CM_Item item, Action onClick, Action<bool>? onHover)
	{
		PatchGroups.Ensure(PatchGroup.Clicks);
		IntPtr pointer = item.Pointer;
		(CM_Item, Action, Action<bool>, int, int) value;
		int num = (Routes.TryGetValue(pointer, out value) ? value.Item4 : Keys.Count);
		if (num == Keys.Count)
		{
			Keys.Add(pointer);
		}
		int num2 = ++_serial;
		Routes[pointer] = (item, onClick, onHover, num, num2);
		return new RouteKey(pointer, num2);
	}

	internal static void Unroute(RouteKey route)
	{
		if (route.Serial != 0 && Routes.TryGetValue(route.Item, out (CM_Item, Action, Action<bool>, int, int) value))
		{
			if (value.Item5 != route.Serial)
			{
				Plugin.Error("ui-menu-route-released-late", "A menu item's route was released after its item was gone; the route now on that address (" + Name(value.Item1) + ") was kept.");
			}
			else
			{
				Remove(route.Item);
			}
		}
	}

	private static void Remove(IntPtr key)
	{
		if (Routes.Remove(key, out (CM_Item, Action, Action<bool>, int, int) value))
		{
			List<IntPtr> keys = Keys;
			IntPtr intPtr = keys[keys.Count - 1];
			Keys.RemoveAt(Keys.Count - 1);
			if (value.Item4 < Keys.Count)
			{
				Keys[value.Item4] = intPtr;
				(CM_Item, Action, Action<bool>, int, int) tuple = Routes[intPtr];
				Routes[intPtr] = (tuple.Item1, tuple.Item2, tuple.Item3, value.Item4, tuple.Item5);
			}
		}
	}

	internal static void PruneDestroyed()
	{
		int num = Math.Min(8, Keys.Count);
		for (int i = 0; i < num; i++)
		{
			if (Keys.Count <= 0)
			{
				break;
			}
			if (_sweep >= Keys.Count)
			{
				_sweep = 0;
			}
			IntPtr key = Keys[_sweep];
			(CM_Item, Action, Action<bool>, int, int) tuple = Routes[key];
			if (tuple.Item1 == null || tuple.Item1.WasCollected)
			{
				Remove(key);
			}
			else
			{
				_sweep++;
			}
		}
	}

	private static string Name(CM_Item item)
	{
		if (!(item == null) && !item.WasCollected)
		{
			return item.gameObject.name;
		}
		return "gone";
	}

	private static bool Press(CM_Item instance)
	{
		if (!Routes.TryGetValue(instance.Pointer, out (CM_Item, Action, Action<bool>, int, int) value))
		{
			string name = instance.gameObject.name;
			if (name.StartsWith("ForgeUI.", StringComparison.Ordinal))
			{
				Plugin.Error("ui-menu-press-has-no-route", "A press on " + name + " has no route; the game's own handler gets it.");
			}
			return true;
		}
		try
		{
			value.Item2();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-menu-click-failed", "Menu click failed: " + ex);
		}
		return false;
	}

	private static void Hover(CM_Item instance, bool inside)
	{
		if (!Routes.TryGetValue(instance.Pointer, out (CM_Item, Action, Action<bool>, int, int) value) || value.Item3 == null)
		{
			return;
		}
		try
		{
			value.Item3(inside);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-menu-hover-failed", "Menu hover failed: " + ex);
		}
	}
}
