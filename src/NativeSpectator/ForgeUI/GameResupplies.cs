using System;
using ForgeCore;
using HarmonyLib;
using Player;
using SNetwork;

namespace ForgeUI;

public sealed class GameResupplies
{
	[PatchGroup(PatchGroup.Resupplies)]
	[HarmonyPatch(typeof(PlayerBackpackManager), "ReceiveAmmoGive")]
	private static class AmmoGiven
	{
		private static void Postfix(pAmmoGive data)
		{
			UIKit.ResuppliesReading.AmmoArrived(data);
		}
	}

	private const int Max = 6;

	public const float Keep = 6f;

	private const float GiftWindow = 3f;

	private readonly Resupply[] _entries = new Resupply[6];

	private int _count;

	private SNet_Player? _ammoGiver;

	private float _ammoGiverAt = -10f;

	private static bool _installed;

	public int Version { get; private set; }

	public int Count
	{
		get
		{
			Expire();
			return _count;
		}
	}

	internal GameResupplies()
	{
	}

	public Resupply Get(int index)
	{
		Expire();
		if ((uint)index >= (uint)_count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return _entries[index];
	}

	internal static void Install()
	{
		if (_installed)
		{
			return;
		}
		_installed = true;
		PatchGroups.Ensure(PatchGroup.Resupplies);
		GameHooks.SupplyGiven.After(delegate(SupplyGift gift, bool ran)
		{
			if (ran)
			{
				UIKit.ResuppliesReading.Given(gift);
			}
		});
	}

	private void Expire()
	{
		float unscaledTime = Frame.UnscaledTime;
		int i;
		for (i = 0; i < _count && unscaledTime - _entries[i].At > 6f; i++)
		{
		}
		if (i != 0)
		{
			Array.Copy(_entries, i, _entries, 0, _count - i);
			_count -= i;
		}
	}

	private void Add(ResupplyKind kind, float amount, SNet_Player? giver)
	{
		Expire();
		if (_count == 6)
		{
			Array.Copy(_entries, 1, _entries, 0, 5);
			_count--;
		}
		_entries[_count++] = new Resupply(kind, amount, giver, Frame.UnscaledTime);
		Version++;
	}

	private void Given(SupplyGift gift)
	{
		try
		{
			PlayerAgent local = Players.Local;
			if (!(local == null) && !(gift.Receiver == null) && !(gift.Receiver.Pointer != local.Pointer))
			{
				SNet_Player sNet_Player = ((gift.Giver != null) ? gift.Giver.Owner : null);
				if (gift.Kind == SupplyKind.Health)
				{
					Add(ResupplyKind.Medi, gift.Standard, sNet_Player);
				}
				else if (gift.Kind == SupplyKind.Ammunition)
				{
					_ammoGiver = sNet_Player;
					_ammoGiverAt = Frame.UnscaledTime;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-resupply-gift-could-not-be-read", "A resource pack gift could not be read; it is not listed: " + ex);
		}
	}

	private void AmmoArrived(pAmmoGive data)
	{
		try
		{
			if (data.targetPlayer.TryGetPlayer(out var player) && !(player == null) && player.IsLocal)
			{
				SNet_Player giver = ((Frame.UnscaledTime - _ammoGiverAt <= 3f) ? _ammoGiver : null);
				_ammoGiver = null;
				_ammoGiverAt = -10f;
				float num = Math.Max(data.ammoStandardRel, data.ammoSpecialRel);
				if (num > 0f)
				{
					Add(ResupplyKind.Ammo, num, giver);
				}
				if (data.ammoClassRel > 0f)
				{
					Add(ResupplyKind.Tool, data.ammoClassRel, giver);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-resupply-ammo-could-not-be-read", "An ammunition gift could not be read; it is not listed: " + ex);
		}
	}
}
