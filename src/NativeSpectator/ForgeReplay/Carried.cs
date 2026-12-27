using System;
using System.Collections.Generic;
using System.Linq;
using HawReplayFoundation;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using LevelGeneration;
using UnityEngine;

namespace ForgeReplay;

internal static class Carried
{
	private sealed class Shown
	{
		internal LG_PickupItem_Sync Item;

		internal GameObject Root;

		internal readonly List<Collider> Off = new List<Collider>();

		internal bool Seen;
	}

	private const ulong PickedUp = 1uL;

	private static readonly Dictionary<ulong, Shown> Held = new Dictionary<ulong, Shown>();

	private static readonly List<ulong> Gone = new List<ulong>();

	private static readonly bool[] LevelItemHeld = new bool[4];

	internal static void Frame(WorldState state)
	{
		foreach (Shown value3 in Held.Values)
		{
			value3.Seen = false;
		}
		Array.Clear(LevelItemHeld);
		WorldStateSetter setter = EventPresenter.Setter;
		ulong key;
		if (setter != null)
		{
			foreach (var (stateKey2, array2) in state.Objects)
			{
				stateKey2.Deconstruct(out var kind, out key);
				ushort num = kind;
				ulong key2 = key;
				byte[] bytes = array2;
				if (num != 27)
				{
					continue;
				}
				PayloadReader payloadReader = PayloadReader.Over(bytes);
				payloadReader.U();
				if (payloadReader.U() != 1)
				{
					continue;
				}
				payloadReader.U();
				payloadReader.Pos();
				ulong num2 = payloadReader.U();
				if (num2 == 0L)
				{
					continue;
				}
				int num3 = (int)(num2 - 1) & 3;
				if (!InHands(state, num3))
				{
					continue;
				}
				LG_PickupItem_Sync lG_PickupItem_Sync = setter.Known(key2);
				if ((object)lG_PickupItem_Sync == null || !Place(num3, out var at, out var rotation))
				{
					continue;
				}
				if (!Held.TryGetValue(key2, out Shown value))
				{
					GameObject gameObject = RootOf(lG_PickupItem_Sync);
					if ((object)gameObject == null)
					{
						continue;
					}
					value = (Held[key2] = new Shown
					{
						Item = lG_PickupItem_Sync,
						Root = gameObject
					});
				}
				value.Seen = true;
				LevelItemHeld[num3] = true;
				Show(value, at, rotation);
			}
		}
		Gone.Clear();
		foreach (KeyValuePair<ulong, Shown> item2 in Held)
		{
			item2.Deconstruct(out key, out var value2);
			ulong item = key;
			Shown shown2 = value2;
			if (!shown2.Seen)
			{
				Put(shown2);
				Gone.Add(item);
			}
		}
		foreach (ulong item3 in Gone)
		{
			Held.Remove(item3);
		}
		for (int i = 0; i < 4; i++)
		{
			StandIn standIn = Puppeteer.StandInOf(i);
			if (standIn != null)
			{
				standIn.Covered = LevelItemHeld[i];
			}
		}
	}

	internal static string Inspect()
	{
		return string.Join("; ", new int[4] { 0, 1, 2, 3 }.Select((int s) => s + ": covered=" + (Puppeteer.StandInOf(s)?.Covered ?? false))) + " level items=" + Held.Count;
	}

	internal static void Clear()
	{
		foreach (Shown value in Held.Values)
		{
			Put(value);
		}
		Held.Clear();
	}

	private static GameObject? RootOf(LG_PickupItem_Sync item)
	{
		CarryItemPickup_Core carryItemPickup_Core = item.GetComponent<CarryItemPickup_Core>();
		if (carryItemPickup_Core == null)
		{
			Il2CppArrayBase<CarryItemPickup_Core> componentsInParent = item.GetComponentsInParent<CarryItemPickup_Core>(includeInactive: true);
			if (componentsInParent.Length > 0)
			{
				carryItemPickup_Core = componentsInParent[0];
			}
		}
		if (!(carryItemPickup_Core != null))
		{
			return null;
		}
		return carryItemPickup_Core.gameObject;
	}

	private static bool InHands(WorldState state, int slot)
	{
		byte[] array = state.PlayerStatus[slot];
		if (array == null)
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(array);
		payloadReader.U();
		payloadReader.U();
		return (byte)payloadReader.U() == 8;
	}

	private static bool Place(int slot, out Vector3 at, out Quaternion rotation)
	{
		at = default(Vector3);
		rotation = Vec.Identity;
		Animator animator = Puppeteer.AnimatorOf(slot);
		Transform transform = ((animator != null) ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null);
		if (animator == null || transform == null)
		{
			return false;
		}
		at = transform.position;
		rotation = Quaternion.Euler(0f, animator.transform.eulerAngles.y, 0f);
		return true;
	}

	private static void Show(Shown shown, Vector3 at, Quaternion rotation)
	{
		try
		{
			GameObject root = shown.Root;
			if (!root.activeSelf)
			{
				root.SetActive(value: true);
			}
			if (shown.Off.Count == 0)
			{
				foreach (Collider componentsInChild in root.GetComponentsInChildren<Collider>(includeInactive: false))
				{
					if (componentsInChild != null && componentsInChild.enabled)
					{
						componentsInChild.enabled = false;
						shown.Off.Add(componentsInChild);
					}
				}
			}
			root.transform.SetPositionAndRotation(at, rotation);
		}
		catch (Exception ex)
		{
			Skipped.Note("a carried item could not be shown in the hands", ex.Message);
		}
	}

	private static void Put(Shown shown)
	{
		try
		{
			if (shown.Item == null || shown.Item.WasCollected)
			{
				return;
			}
			foreach (Collider item in shown.Off)
			{
				if (item != null && !item.WasCollected)
				{
					item.enabled = true;
				}
			}
			shown.Off.Clear();
			if (shown.Item.GetCurrentState().status == ePickupItemStatus.PickedUp && shown.Root != null)
			{
				shown.Root.SetActive(value: false);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("A carried item could not be put back: " + ex.Message);
		}
	}
}
