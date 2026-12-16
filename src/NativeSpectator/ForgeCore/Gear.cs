using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AIGraph;
using GameData;
using Gear;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeCore;

public static class Gear
{
	public delegate System.Collections.Generic.IReadOnlyList<GearIDRange>? OfferProjection(InventorySlot slot, System.Collections.Generic.IReadOnlyList<GearIDRange> offered);

	public delegate GearIDRange? LocalAdmission(GearIDRange requested);

	private sealed class OfferOwner
	{
		internal readonly OfferProjection Offers;

		internal readonly LocalAdmission? Admit;

		internal OfferOwner(OfferProjection offers, LocalAdmission? admit)
		{
			Offers = offers;
			Admit = admit;
		}
	}

	private sealed class OfferRegistration : IDisposable
	{
		private OfferOwner? _entry;

		internal OfferRegistration(OfferOwner entry)
		{
			_entry = entry;
		}

		public void Dispose()
		{
			if (_entry != null)
			{
				OfferOwners.Remove(_entry);
				_entry = null;
			}
		}
	}

	private sealed class ToolSlotWatch
	{
		internal PlayerBackpack? Backpack;

		internal string Owner = "";

		internal string Step = "";

		internal string Item = "";

		internal bool Deployed;

		internal int Status;
	}

	private static bool _slotPatched;

	private static readonly Il2CppSystem.Collections.Generic.List<ItemEquippable> Owners = new Il2CppSystem.Collections.Generic.List<ItemEquippable>();

	private static (string Owner, Func<BulletWeapon, float, float> Factor)[] _reloadLeases = Array.Empty<(string, Func<BulletWeapon, float, float>)>();

	private static readonly PropertyInfo[] ArchetypeProperties = (from p in typeof(ArchetypeDataBlock).GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public)
		where p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0
		select p).ToArray();

	private static readonly System.Collections.Generic.List<OfferOwner> OfferOwners = new System.Collections.Generic.List<OfferOwner>();

	private static readonly System.Collections.Generic.List<Func<string?, bool>> ToolSlotMarks = new System.Collections.Generic.List<Func<string, bool>>();

	private static readonly System.Collections.Generic.HashSet<IntPtr> ToolSlotSentries = new System.Collections.Generic.HashSet<IntPtr>();

	private static int _toolSlotDepth;

	public static SpecialSlot SpecialSlot
	{
		get
		{
			if (!_slotPatched)
			{
				Patches.Ensure("Gear.SpecialSlot", typeof(SpecialSlotHooks));
				_slotPatched = true;
			}
			return ForgeCore.SpecialSlot.Local;
		}
	}

	public static uint ArchetypeId(GearIDRange gear)
	{
		GearCategoryDataBlock block = GameDataBlockBase<GearCategoryDataBlock>.GetBlock(gear.GetCompID(eGearComponent.Category));
		if (block == null)
		{
			return 0u;
		}
		return (eWeaponFireMode)gear.GetCompID(eGearComponent.FireMode) switch
		{
			eWeaponFireMode.Semi => block.SemiArchetype,
			eWeaponFireMode.Burst => block.BurstArchetype,
			eWeaponFireMode.Auto => block.AutoArchetype,
			eWeaponFireMode.SemiBurst => block.SemiBurstArchetype,
			_ => 0u,
		};
	}

	public static ItemEquippable? ItemOf(GearPartHolder? holder)
	{
		if (holder == null)
		{
			return null;
		}
		holder.GetComponentsInParent(includeInactive: true, Owners);
		ItemEquippable result = ((Owners.Count > 0) ? Owners[0] : null);
		Owners.Clear();
		return result;
	}

	public static GearAssetReading Prepare(GearIDRange gear)
	{
		return GearEffectAssets.Prepare(gear);
	}

	public static GearAssetReading PrepareSentry()
	{
		return GearEffectAssets.PrepareSentry();
	}

	public static bool SentryAmmoReady(PlayerAgent owner)
	{
		float pool;
		return TryClassPool(owner, out pool);
	}

	public static (float Ammo, float Cap) SpawnSentry(string gearJson, ItemReplicationManager.delItemCallback onSpawned, Vector3 position, Quaternion rotation, AIG_CourseNode? node, PlayerAgent owner, float initialAmmo, float ammoCap)
	{
		return SpawnSentry(new GearIDRange(gearJson), onSpawned, position, rotation, node, owner, initialAmmo, ammoCap);
	}

	public static (float Ammo, float Cap) SpawnSentry(GearIDRange gear, ItemReplicationManager.delItemCallback onSpawned, Vector3 position, Quaternion rotation, AIG_CourseNode? node, PlayerAgent owner, float initialAmmo, float ammoCap)
	{
		if (!TryClassPool(owner, out var pool))
		{
			throw new InvalidOperationException("The class-ammunition pool is not readable yet; ask SentryAmmoReady first.");
		}
		ItemReplicationManager.SpawnGear(gear, onSpawned, ItemMode.Instance, position, rotation, node, owner, initialAmmo * pool, ammoCap * pool);
		return (Ammo: initialAmmo * pool, Cap: ammoCap * pool);
	}

	public static (float Ammo, float Cap) SpawnSentry(string gearJson, string publicGearName, ItemReplicationManager.delItemCallback onSpawned, Vector3 position, Quaternion rotation, AIG_CourseNode? node, PlayerAgent owner, float initialAmmo, float ammoCap)
	{
		return SpawnSentry(new GearIDRange(gearJson)
		{
			PublicGearName = publicGearName
		}, onSpawned, position, rotation, node, owner, initialAmmo, ammoCap);
	}

	private static bool TryClassPool(PlayerAgent owner, out float pool)
	{
		pool = 0f;
		if (owner.Owner == null || !PlayerBackpackManager.TryGetBackpack(owner.Owner, out var backpack) || backpack?.Slots == null)
		{
			return false;
		}
		int num = 3;
		ItemEquippable itemEquippable = ((num >= backpack.Slots.Length) ? null : backpack.Slots[num]?.Instance?.TryCast<ItemEquippable>());
		if (itemEquippable == null || itemEquippable.Pointer == IntPtr.Zero)
		{
			return false;
		}
		pool = itemEquippable.GetClassAmmoMaxCap(owner.Owner);
		return pool > 0f;
	}

	public static GearAssetReading EquipLocal(GearIDRange gear)
	{
		GearAssetReading result = GearEffectAssets.Prepare(gear);
		if (result.Status == GearAssetStatus.Ready)
		{
			PlayerBackpackManager.EquipLocalGear(gear);
		}
		return result;
	}

	public static void SetLocalAmmoType(AmmoType type, float costOfBullet, int magazine)
	{
		(PlayerBackpackManager.LocalBackpack?.AmmoStorage ?? throw new InvalidOperationException("The local player has no ammunition storage.")).SetupAmmoType(type, costOfBullet, magazine);
	}

	public static GearAssetReading EquipBot(SNet_Player bot, GearIDRange gear)
	{
		GearAssetReading result = GearEffectAssets.Prepare(gear);
		if (result.Status == GearAssetStatus.Ready)
		{
			PlayerBackpackManager.EquipBotGear(bot, gear);
		}
		return result;
	}

	public static bool WriteLocalAmmo(AmmoType type, BulletWeapon weapon, float reserve, int magazine)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		PlayerAmmoStorage playerAmmoStorage = PlayerBackpackManager.LocalBackpack?.AmmoStorage ?? throw new InvalidOperationException("The local player has no ammunition storage.");
		object obj = type switch
		{
			AmmoType.Standard => playerAmmoStorage.StandardAmmo,
			AmmoType.Special => playerAmmoStorage.SpecialAmmo,
			AmmoType.Class => playerAmmoStorage.ClassAmmo,
			_ => throw new ArgumentOutOfRangeException("type", type, "Only standard, special and class ammunition have a reserve."),
		};
		((InventorySlotAmmo)obj).AmmoInPack = reserve;
		weapon.SetCurrentClip(magazine);
		playerAmmoStorage.UpdateAllAmmoUI();
		PlayerBackpackManager.ForceLocalAmmoStorageUpdate();
		if (((InventorySlotAmmo)obj).AmmoInPack == reserve)
		{
			return weapon.GetCurrentClip() == magazine;
		}
		return false;
	}

	public static void LeaseReload(string owner, Func<BulletWeapon, float, float>? factor)
	{
		string owner2 = owner;
		if (owner2 == null)
		{
			throw new ArgumentNullException("owner");
		}
		Patches.Ensure("Gear.Reload", typeof(GearReloadHooks));
		(string, Func<BulletWeapon, float, float>)[] array = Array.FindAll(_reloadLeases, ((string Owner, Func<BulletWeapon, float, float> Factor) lease) => lease.Owner != owner2);
		(string, Func<BulletWeapon, float, float>)[] reloadLeases;
		if (factor == null)
		{
			reloadLeases = array;
		}
		else
		{
			(string, Func<BulletWeapon, float, float>)[] array2 = array;
			int num = 0;
			(string, Func<BulletWeapon, float, float>)[] array3 = new(string, Func<BulletWeapon, float, float>)[1 + array2.Length];
			(string, Func<BulletWeapon, float, float>)[] array4 = array2;
			foreach ((string, Func<BulletWeapon, float, float>) tuple in array4)
			{
				array3[num] = tuple;
				num++;
			}
			array3[num] = (owner2, factor);
			num++;
			reloadLeases = array3;
		}
		_reloadLeases = reloadLeases;
	}

	internal static float ReloadFactor(BulletWeapon weapon, float duration)
	{
		float num = 1f;
		(string, Func<BulletWeapon, float, float>)[] reloadLeases = _reloadLeases;
		for (int i = 0; i < reloadLeases.Length; i++)
		{
			(string, Func<BulletWeapon, float, float>) tuple = reloadLeases[i];
			num *= tuple.Item2(weapon, duration);
		}
		return num;
	}

	public static ArchetypeDataBlock CopyArchetype(ArchetypeDataBlock source)
	{
		ArchetypeDataBlock archetypeDataBlock = new ArchetypeDataBlock();
		PropertyInfo[] archetypeProperties = ArchetypeProperties;
		foreach (PropertyInfo propertyInfo in archetypeProperties)
		{
			propertyInfo.SetValue(archetypeDataBlock, propertyInfo.GetValue(source));
		}
		archetypeDataBlock.persistentID = source.persistentID;
		return archetypeDataBlock;
	}

	public static RecoilDataBlock ScaledRecoil(RecoilDataBlock source, float multiplier)
	{
		RecoilDataBlock recoilDataBlock = source.MemberwiseClone().Cast<RecoilDataBlock>();
		recoilDataBlock.power = new MinMaxValue
		{
			Min = source.power.Min * multiplier,
			Max = source.power.Max * multiplier
		};
		recoilDataBlock.hipFireCrosshairRecoilPop = source.hipFireCrosshairRecoilPop * multiplier;
		recoilDataBlock.recoilPosImpulse = source.recoilPosImpulse * multiplier;
		recoilDataBlock.recoilPosShift = source.recoilPosShift * multiplier;
		recoilDataBlock.recoilRotImpulse = source.recoilRotImpulse * multiplier;
		recoilDataBlock.concussionIntensity = source.concussionIntensity * multiplier;
		return recoilDataBlock;
	}

	public static IDisposable RestrictOffers(string owner, Func<InventorySlot, GearIDRange, bool> keep)
	{
		Func<InventorySlot, GearIDRange, bool> keep2 = keep;
		string owner2 = owner;
		if (string.IsNullOrWhiteSpace(owner2))
		{
			throw new ArgumentException("Name the owner (its plugin GUID).", "owner");
		}
		if (keep2 == null)
		{
			throw new ArgumentNullException("keep");
		}
		return ProjectOffers(owner2, delegate(InventorySlot slot, System.Collections.Generic.IReadOnlyList<GearIDRange> offered)
		{
			System.Collections.Generic.List<GearIDRange> list = new System.Collections.Generic.List<GearIDRange>(offered.Count);
			foreach (GearIDRange item in offered)
			{
				if (keep2(slot, item))
				{
					list.Add(item);
				}
			}
			return (list.Count != offered.Count) ? list : null;
		}, delegate(GearIDRange requested)
		{
			InventorySlot? inventorySlot = SlotOf(requested);
			if (!inventorySlot.HasValue || keep2(inventorySlot.Value, requested))
			{
				return requested;
			}
			Il2CppReferenceArray<GearIDRange> allGearForSlot = GearManager.GetAllGearForSlot(inventorySlot.Value);
			if (allGearForSlot != null && allGearForSlot.Length > 0)
			{
				return allGearForSlot[0];
			}
			ModLog logger = Plugin.Logger;
			InventorySlot? inventorySlot2 = inventorySlot;
			string code = "core-gear-restriction-left-slot-empty-" + inventorySlot2.ToString();
			string text = owner2;
			inventorySlot2 = inventorySlot;
			logger.ErrorOnce(code, text + " allows no gear for the " + inventorySlot2.ToString() + " slot, so the choice for it was refused; the slot stays as the game has it.");
			return (GearIDRange?)null;
		});
	}

	public static IDisposable ProjectOffers(string owner, OfferProjection offers, LocalAdmission? admit = null)
	{
		if (string.IsNullOrWhiteSpace(owner))
		{
			throw new ArgumentException("Name the owner (its plugin GUID).", "owner");
		}
		if (offers == null)
		{
			throw new ArgumentNullException("offers");
		}
		Patches.Ensure("Gear.Offers", typeof(GearOfferHooks));
		OfferOwner offerOwner = new OfferOwner(Guard(owner, offers), (admit == null) ? null : Guard(owner, admit));
		OfferOwners.Add(offerOwner);
		return new OfferRegistration(offerOwner);
	}

	private static OfferProjection Guard(string owner, OfferProjection offers)
	{
		OfferProjection offers2 = offers;
		string owner2 = owner;
		return delegate(InventorySlot slot, System.Collections.Generic.IReadOnlyList<GearIDRange> offered)
		{
			try
			{
				return offers2(slot, offered);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-gear-offer-projection-" + owner2, owner2 + " failed to project the gear offer; the game's offer stands: " + ex);
				return (System.Collections.Generic.IReadOnlyList<GearIDRange>?)null;
			}
		};
	}

	private static LocalAdmission Guard(string owner, LocalAdmission admit)
	{
		LocalAdmission admit2 = admit;
		string owner2 = owner;
		return delegate(GearIDRange requested)
		{
			try
			{
				return admit2(requested);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-gear-admission-" + owner2, owner2 + " failed to rule on a gear choice; the choice stands: " + ex);
				return requested;
			}
		};
	}

	private static InventorySlot? SlotOf(GearIDRange gear)
	{
		return GameDataBlockBase<ItemDataBlock>.GetBlock(gear.GetCompID(eGearComponent.BaseItem))?.inventorySlot;
	}

	internal static Il2CppReferenceArray<GearIDRange>? Project(InventorySlot slot, Il2CppReferenceArray<GearIDRange> offered)
	{
		if (OfferOwners.Count == 0 || offered == null)
		{
			return null;
		}
		GearIDRange[] array = new GearIDRange[offered.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = offered[i];
		}
		System.Collections.Generic.IReadOnlyList<GearIDRange> readOnlyList = array;
		bool flag = false;
		OfferOwner[] array2 = OfferOwners.ToArray();
		for (int j = 0; j < array2.Length; j++)
		{
			System.Collections.Generic.IReadOnlyList<GearIDRange> readOnlyList2 = array2[j].Offers(slot, readOnlyList);
			if (readOnlyList2 != null)
			{
				readOnlyList = readOnlyList2;
				flag = true;
			}
		}
		if (!flag)
		{
			return null;
		}
		GearIDRange[] array3 = new GearIDRange[readOnlyList.Count];
		for (int k = 0; k < array3.Length; k++)
		{
			array3[k] = readOnlyList[k];
		}
		return array3;
	}

	internal static GearIDRange? Admit(GearIDRange requested)
	{
		GearIDRange gearIDRange = requested;
		OfferOwner[] array = OfferOwners.ToArray();
		foreach (OfferOwner offerOwner in array)
		{
			if (offerOwner.Admit != null && gearIDRange != null)
			{
				gearIDRange = offerOwner.Admit(gearIDRange);
			}
		}
		return gearIDRange;
	}

	public static void KeepToolSlot(Func<string?, bool> carriesMark)
	{
		if (carriesMark == null)
		{
			throw new ArgumentNullException("carriesMark");
		}
		if (ToolSlotMarks.Count == 0)
		{
			GameHooks.BackpackDeployed.Before(delegate(BackpackDeploy call)
			{
				if (_toolSlotDepth > 0 && call.Slot == InventorySlot.GearClass)
				{
					call.Skip();
				}
			});
			GameHooks.SentrySpawned.Around(StartToolSlotSpawn, delegate((SentryGunInstance Sentry, pGearSpawnData Data) _, ToolSlotWatch watch, bool _)
			{
				EndToolSlotWatch(watch);
			}, delegate((SentryGunInstance Sentry, pGearSpawnData Data) _, ToolSlotWatch watch, Exception _)
			{
				EndToolSlotWatch(watch);
			});
			GameHooks.SentryLifecycle.Around(StartToolSlotStep, delegate(SentryCall call, ToolSlotWatch watch, bool _)
			{
				EndToolSlotStep(call, watch);
			}, delegate(SentryCall _, ToolSlotWatch watch, Exception _)
			{
				EndToolSlotWatch(watch);
			});
		}
		ToolSlotMarks.Add(carriesMark);
	}

	public static bool IsToolSlotKept(IntPtr sentry)
	{
		return ToolSlotSentries.Contains(sentry);
	}

	internal static void ForgetToolSlotSentries()
	{
		ToolSlotSentries.Clear();
	}

	private static ToolSlotWatch? StartToolSlotSpawn((SentryGunInstance Sentry, pGearSpawnData Data) call)
	{
		try
		{
			string data = call.Data.gearIDRange.publicName.data;
			bool flag = false;
			foreach (Func<string, bool> toolSlotMark in ToolSlotMarks)
			{
				if (toolSlotMark(data))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return null;
			}
			ToolSlotSentries.Add(call.Sentry.Pointer);
			call.Data.owner.TryGetPlayer(out var player);
			PlayerBackpack backpack;
			return BeginToolSlotWatch((player != null && PlayerBackpackManager.TryGetBackpack(player, out backpack)) ? backpack : null, player?.NickName ?? "(unknown)", "spawn");
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-could-not-guard-tool-slot-spawning", "Could not guard the tool slot for a spawning sentry: " + ex);
			return null;
		}
	}

	private static ToolSlotWatch? StartToolSlotStep(SentryCall call)
	{
		try
		{
			if (!ToolSlotSentries.Contains(call.Sentry.Pointer))
			{
				return null;
			}
			PlayerBackpack belongsToBackpack = call.Sentry.m_belongsToBackpack;
			return BeginToolSlotWatch(belongsToBackpack, belongsToBackpack?.Owner?.NickName ?? "(unknown)", call.Step.ToString());
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-could-not-guard-tool-slot-sentry", "Could not guard the tool slot for a sentry: " + ex);
			return null;
		}
	}

	private static void EndToolSlotStep(SentryCall call, ToolSlotWatch? watch)
	{
		EndToolSlotWatch(watch);
		if (call.Step == SentryStep.Destroy)
		{
			ToolSlotSentries.Remove(call.Sentry.Pointer);
		}
	}

	private static ToolSlotWatch BeginToolSlotWatch(PlayerBackpack? backpack, string owner, string step)
	{
		_toolSlotDepth++;
		ToolSlotWatch toolSlotWatch = new ToolSlotWatch
		{
			Owner = owner,
			Step = step
		};
		if (backpack != null && backpack.Pointer != IntPtr.Zero)
		{
			toolSlotWatch.Backpack = backpack;
			ReadToolSlot(backpack, toolSlotWatch);
		}
		return toolSlotWatch;
	}

	private static void EndToolSlotWatch(ToolSlotWatch? watch)
	{
		if (watch == null)
		{
			return;
		}
		if (_toolSlotDepth > 0)
		{
			_toolSlotDepth--;
		}
		PlayerBackpack backpack = watch.Backpack;
		if (backpack == null || backpack.Pointer == IntPtr.Zero)
		{
			return;
		}
		try
		{
			string item = watch.Item;
			bool deployed = watch.Deployed;
			int status = watch.Status;
			ReadToolSlot(backpack, watch);
			if (!(watch.Item == item) || watch.Deployed != deployed || watch.Status != status)
			{
				Plugin.Logger.Error("core-sentry-changed-tool-slot-during-before", "A sentry changed the tool slot of " + watch.Owner + " during " + watch.Step + " (before " + item + ", deployed " + deployed + ", status " + status + "; after " + watch.Item + ", deployed " + watch.Deployed + ", status " + watch.Status + "); restoring it.");
				backpack.SetDeployed(InventorySlot.GearClass, deployed);
				backpack.UpdateItemStatus(InventorySlot.GearClass, (eInventoryItemStatus)status);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-could-not-verify-tool-slot", "Could not verify the tool slot after a sentry " + watch.Step + ": " + ex);
		}
	}

	private static void ReadToolSlot(PlayerBackpack backpack, ToolSlotWatch into)
	{
		into.Deployed = backpack.IsDeployed(InventorySlot.GearClass);
		if (!backpack.TryGetBackpackItem(InventorySlot.GearClass, out var backpackItem) || backpackItem == null)
		{
			into.Item = "(empty)";
			into.Status = 0;
		}
		else
		{
			into.Item = backpackItem.Name ?? "(unnamed)";
			into.Status = (int)backpackItem.Status;
		}
	}
}
