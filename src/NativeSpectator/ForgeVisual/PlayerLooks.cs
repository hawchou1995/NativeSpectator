using System;
using System.Collections.Generic;
using SNetwork;
using UnityEngine;

namespace ForgeVisual;

public static class PlayerLooks
{
	private static readonly LookRouter<PlayerLookProvision> Router = new LookRouter<PlayerLookProvision>();

	private static readonly Dictionary<IntPtr, (Transform Root, IntPtr Body)> Hung = new Dictionary<IntPtr, (Transform, IntPtr)>();

	private static readonly List<IntPtr> Gone = new List<IntPtr>();

	internal static PlayerLookProvision? Current => Router.Provider;

	public static event Action<SNet_Player>? Changed;

	public static PlayerLookProvision? Provide(string id, IPlayerLookProvider provider)
	{
		PlayerLookProvision playerLookProvision = new PlayerLookProvision(id, provider);
		if (Router.Provide(id, playerLookProvision))
		{
			return playerLookProvision;
		}
		Plugin.Logger.ErrorOnce("visual-player-look-provider-taken", "ForgeVisual player looks: " + id + " is refused, " + Router.Id + " already provides them.");
		return null;
	}

	public static PlayerLook? Describe(SNet_Player player)
	{
		PlayerLookProvision current = Current;
		if (current == null || player == null)
		{
			return null;
		}
		try
		{
			byte[] array = current.Provider.Describe(player);
			return (array != null) ? new PlayerLook?(new PlayerLook(current.Id, array)) : null;
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-player-look-describe", "ForgeVisual player looks: " + current.Id + " failed to describe a player: " + ex.Message);
			return null;
		}
	}

	public static ILookDress? Dress(PlayerLook look, Animator body)
	{
		PlayerLookProvision playerLookProvision = Router.For(look);
		if (playerLookProvision == null || body == null)
		{
			return null;
		}
		try
		{
			return playerLookProvision.Provider.Dress(look.Data, body);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-player-look-dress", "ForgeVisual player looks: " + playerLookProvision.Id + " failed to wear a look: " + ex.Message);
			return null;
		}
	}

	public static void Hang(GameObject model, Animator body)
	{
		if (model == null || body == null)
		{
			throw new ArgumentNullException((model == null) ? "model" : "body");
		}
		if (Hung.Count > 0)
		{
			Gone.Clear();
			foreach (var (item, tuple2) in Hung)
			{
				if (tuple2.Item1 == null || tuple2.Item1.WasCollected)
				{
					Gone.Add(item);
				}
			}
			foreach (IntPtr item2 in Gone)
			{
				Hung.Remove(item2);
			}
		}
		Transform transform = model.transform;
		transform.SetParent(body.transform, worldPositionStays: false);
		Hung[transform.Pointer] = (transform, body.Pointer);
	}

	public static bool Worn(Transform node)
	{
		if (Hung.Count == 0)
		{
			return false;
		}
		Transform transform = node;
		while (transform != null)
		{
			if (Hung.TryGetValue(transform.Pointer, out (Transform, IntPtr) value) && value.Item1 != null && !value.Item1.WasCollected)
			{
				return true;
			}
			transform = transform.parent;
		}
		return false;
	}

	internal static void HungOn(IntPtr body, List<Transform> into)
	{
		into.Clear();
		foreach (var value in Hung.Values)
		{
			if (value.Body == body && value.Root != null && !value.Root.WasCollected)
			{
				into.Add(value.Root);
			}
		}
	}

	internal static void Withdraw(PlayerLookProvision provision)
	{
		Router.Withdraw(provision);
	}

	internal static void Raise(SNet_Player player)
	{
		try
		{
			PlayerLooks.Changed?.Invoke(player);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-player-look-changed", "ForgeVisual player looks: a Changed handler threw: " + ex.Message);
		}
	}
}
