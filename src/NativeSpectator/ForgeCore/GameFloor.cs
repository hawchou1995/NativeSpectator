using System.Collections.Generic;
using ChainedPuzzles;
using UnityEngine;

namespace ForgeCore;

public static class GameFloor
{
	public static void ResetScanner(CP_PlayerScanner scanner, bool restart)
	{
		scanner.StopScan();
		if (restart)
		{
			scanner.StartScan();
		}
	}

	public static IEnumerable<Component?> Components(Transform root)
	{
		Stack<(Transform Transform, int Child)> pending = new Stack<(Transform, int)>();
		pending.Push((root, -1));
		while (pending.Count > 0)
		{
			yield return null;
			var (node, num) = pending.Pop();
			if (node == null)
			{
				continue;
			}
			if (num == -1)
			{
				foreach (Component component in node.gameObject.GetComponents<Component>())
				{
					yield return component;
				}
				num = 0;
			}
			if (num < node.childCount)
			{
				pending.Push((node, num + 1));
				pending.Push((node.GetChild(num), -1));
			}
		}
	}
}
