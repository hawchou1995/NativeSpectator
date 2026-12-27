using System;
using System.Collections.Generic;
using Enemies;
using HawReplayFoundation;
using HawReplayUI;
using HawReplayVisual;
using UnityEngine;

namespace ForgeReplay;

internal static class EnemyMarks
{
	private const float Every = 0.2f;

	private static readonly EnemyOutlineStyle Style = new EnemyOutlineStyle
	{
		Range = 100f,
		FadeDistance = 10f,
		MaxEnemies = 128
	};

	private static readonly EnemyOutlineTracker Tracker = new EnemyOutlineTracker();

	private static readonly Dictionary<int, EnemyAgent> Agents = new Dictionary<int, EnemyAgent>();

	private static readonly Dictionary<int, (IntPtr Agent, EnemyAlert Alert, bool Watched, OutlineHandle? Handle)> Shown = new Dictionary<int, (IntPtr, EnemyAlert, bool, OutlineHandle)>();

	private static readonly HashSet<int> Keep = new HashSet<int>();

	private static readonly List<int> Drop = new List<int>();

	private static float _next;

	internal static bool On { get; set; }

	internal static int Count => Shown.Count;

	internal static void Tick(WorldState state, Vector3 camera, Vector3 forward)
	{
		if (!On)
		{
			Clear();
			return;
		}
		float unscaledTime = Frame.UnscaledTime;
		if (unscaledTime < _next)
		{
			return;
		}
		_next = unscaledTime + 0.2f;
		Agents.Clear();
		foreach (var (num, enemyAgent) in Puppeteer.Visible())
		{
			if (!(enemyAgent == null) && !enemyAgent.WasCollected)
			{
				Vector3 position = enemyAgent.transform.position;
				Tracker.Set(num, enemyAgent.GetInstanceID(), position.x, position.y, position.z, EnemyAlerts.Settle((EnemyAlert)(state.Poses[num].State & 3u), state.EnemyLocomotion[num]));
				Agents[num] = enemyAgent;
			}
		}
		for (int i = 0; i < Tracker.Capacity; i++)
		{
			if (Tracker.Used(i) && !Agents.ContainsKey(i))
			{
				Tracker.Release(i);
			}
		}
		Tracker.Select(Style, camera.x, camera.y, camera.z, forward.x, forward.y, forward.z);
		Keep.Clear();
		for (int j = 0; j < Tracker.SelectedCount; j++)
		{
			Mark(Tracker.SelectedSlot(j), Tracker.SelectedState(j));
		}
		int enemy = ReplayCamera.Enemy;
		if (enemy >= 0 && !Keep.Contains(enemy) && Agents.ContainsKey(enemy))
		{
			Mark(enemy, EnemyAlert.Hunting);
		}
		Drop.Clear();
		foreach (int key in Shown.Keys)
		{
			if (!Keep.Contains(key))
			{
				Drop.Add(key);
			}
		}
		foreach (int item in Drop)
		{
			Shown[item].Handle?.Remove();
			Shown.Remove(item);
		}
	}

	private static void Mark(int entity, EnemyAlert alert)
	{
		EnemyAgent enemyAgent = Agents[entity];
		bool flag = entity == ReplayCamera.Enemy;
		Keep.Add(entity);
		if (Shown.TryGetValue(entity, out (IntPtr, EnemyAlert, bool, OutlineHandle) value) && value.Item1 == enemyAgent.Pointer && value.Item2 == alert && value.Item3 == flag)
		{
			OutlineHandle item = value.Item4;
			if (item != null && item.Active)
			{
				return;
			}
		}
		value.Item4?.Remove();
		OutlineColor color = (flag ? new OutlineColor(UIKitColors.MenuOver.r, UIKitColors.MenuOver.g, UIKitColors.MenuOver.b) : Colour(alert));
		Shown[entity] = (enemyAgent.Pointer, alert, flag, Outlines.Add("NAinfini.ForgeReplay", enemyAgent, color));
	}

	private static OutlineColor Colour(EnemyAlert alert)
	{
		Color color = alert switch
		{
			EnemyAlert.Awake => UIKitColors.Warn,
			EnemyAlert.Hunting => UIKitColors.Alert,
			_ => UIKitColors.GameText,
		};
		return new OutlineColor(color.r, color.g, color.b, Style.ColorOf(alert).A);
	}

	internal static void Clear()
	{
		if (Shown.Count == 0)
		{
			return;
		}
		foreach (var value in Shown.Values)
		{
			value.Handle?.Remove();
		}
		Shown.Clear();
		Tracker.ClearSelection();
		_next = 0f;
	}
}
