using System;
using System.Collections.Generic;
using Il2CppSystem;
using Player;
using UnityEngine;

namespace ForgeCore;

public static class HoldPoint
{
	private static readonly HashSet<System.IntPtr> Shut = new HashSet<System.IntPtr>();

	internal static System.Action NeedShutHook { get; set; } = delegate
	{
	};

	internal static bool IsShut(Interact_Timed interact)
	{
		if (Shut.Count != 0)
		{
			return Shut.Contains(interact.Pointer);
		}
		return false;
	}

	internal static void ForgetAll()
	{
		Shut.Clear();
	}

	public static void Configure(Interact_Timed interact, BoxCollider collider, float seconds, string prompt)
	{
		interact.m_colliderToOwn = collider;
		interact.InteractDuration = seconds;
		interact.InteractionMessage = prompt;
		interact.OnlyActiveWhenLookingStraightAt = true;
		interact.RequireCollisionCheck = true;
		interact.AbortOnDotOrDistanceDiff = true;
	}

	public static void Subscribe(Interact_Timed interact, Il2CppSystem.Action<PlayerAgent, bool> selected, Il2CppSystem.Func<PlayerAgent, bool> canInteract, Il2CppSystem.Action<float> timer, Il2CppSystem.Action aborted, Il2CppSystem.Action<PlayerAgent> triggered)
	{
		interact.add_OnInteractionSelected(selected);
		interact.add_ExternalPlayerCanInteract(canInteract);
		interact.add_TimerUpdated(timer);
		interact.add_OnInteractionEvaluationAbort(aborted);
		interact.add_OnInteractionTriggered(triggered);
	}

	public static void Unsubscribe(Interact_Timed interact, Il2CppSystem.Action<PlayerAgent, bool> selected, Il2CppSystem.Func<PlayerAgent, bool> canInteract, Il2CppSystem.Action<float> timer, Il2CppSystem.Action aborted, Il2CppSystem.Action<PlayerAgent> triggered)
	{
		interact.remove_OnInteractionSelected(selected);
		interact.remove_ExternalPlayerCanInteract(canInteract);
		interact.remove_TimerUpdated(timer);
		interact.remove_OnInteractionEvaluationAbort(aborted);
		interact.remove_OnInteractionTriggered(triggered);
	}

	public static void SetActive(Interact_Timed interact, bool active)
	{
		interact.SetActive(active);
	}

	public static void Disable(Interact_Timed interact)
	{
		if (interact == null)
		{
			throw new System.ArgumentNullException("interact");
		}
		NeedShutHook();
		Shut.Add(interact.Pointer);
		if (interact.IsActive)
		{
			interact.SetActive(active: false);
		}
		if (interact.enabled)
		{
			interact.enabled = false;
		}
	}

	public static void Enable(Interact_Timed interact)
	{
		if (interact == null)
		{
			throw new System.ArgumentNullException("interact");
		}
		Shut.Remove(interact.Pointer);
		interact.enabled = true;
		interact.SetActive(active: true);
	}

	public static void SetPrompt(Interact_Timed interact, string prompt)
	{
		interact.InteractionMessage = prompt;
	}
}
