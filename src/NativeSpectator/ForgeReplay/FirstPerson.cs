using System;
using System.Collections.Generic;
using HawReplayFoundation;
using Gear;
using Player;
using UnityEngine;

namespace ForgeReplay;

internal static class FirstPerson
{
	private enum Move
	{
		None,
		Idle,
		Walk,
		Run
	}

	private enum Charging
	{
		None,
		Up,
		Done
	}

	private const float WalkSpeed = 0.3f;

	private static readonly InventorySlot[] ItemSlots = new InventorySlot[3]
	{
		InventorySlot.ResourcePack,
		InventorySlot.Consumable,
		InventorySlot.InLevelCarry
	};

	private static readonly uint[] _placed = new uint[ItemSlots.Length];

	private static readonly float[] _outAt = new float[ItemSlots.Length];

	private static readonly HashSet<(int Slot, uint Item)> _unplaceable = new HashSet<(int, uint)>();

	private const float ItemLetGoSeconds = 0.5f;

	private static bool _hooked;

	private static bool _have;

	private static bool _lamp;

	private static bool _aiming;

	private static Vector3 _eye;

	private static Quaternion _rotation;

	private static int _wanted = -1;

	private static int _lastWield = -1;

	private static int _equipFor = -1;

	private static int _lastLocomotion = -1;

	private static int _swing;

	private const float GiveUpSeconds = 20f;

	private static string[] _loadout = Array.Empty<string>();

	private static string _keptFrom = "";

	private static bool[] _on = Array.Empty<bool>();

	private static float[] _asked = Array.Empty<float>();

	private static float _nextEquip;

	private static float _nextWield;

	private static float _speed;

	private static Move _move;

	private const float SettleSeconds = 0.8f;

	private static float _settleUntil;

	private const float LookJumpDegrees = 45f;

	private static bool _lookKnown;

	private static float _lastYaw;

	private static float _lastPitch;

	private static Vector2 _lookInput;

	private const float WalkFullSpeed = 2f;

	private static float _walkInertia;

	private static float _runInertia;

	private static uint _shotMs = uint.MaxValue;

	private static ItemEquippable? _shotItem;

	private static Charging _charge;

	private static bool _left;

	private static bool _fireHeld;

	private static long _cancelAtMs = -1L;

	private static InputLease? _fire;

	private const long CancelGraceMs = 150L;

	internal static bool Active
	{
		get
		{
			if (Replayer.Active)
			{
				return ReplayCamera.Eyes;
			}
			return false;
		}
	}

	internal static bool Aiming
	{
		get
		{
			if (Active)
			{
				return _aiming;
			}
			return false;
		}
	}

	internal static bool Settling
	{
		get
		{
			if (Active)
			{
				return HawReplayFoundation.Frame.UnscaledTime < _settleUntil;
			}
			return false;
		}
	}

	internal static int GearDone
	{
		get
		{
			int num = 0;
			if (_equipFor >= 0)
			{
				bool[] on = _on;
				for (int i = 0; i < on.Length; i++)
				{
					if (on[i])
					{
						num++;
					}
				}
			}
			return num;
		}
	}

	internal static bool GearOn
	{
		get
		{
			if (_equipFor < 0)
			{
				return false;
			}
			bool[] on = _on;
			for (int i = 0; i < on.Length; i++)
			{
				if (!on[i])
				{
					return false;
				}
			}
			return true;
		}
	}

	private static void Settle()
	{
		_settleUntil = HawReplayFoundation.Frame.UnscaledTime + 0.8f;
	}

	internal static void Install()
	{
		if (!_hooked)
		{
			_hooked = true;
			GameHooks.FirstPersonHolderLateUpdate.Before(Force);
			GameHooks.FirstPersonHolderLateUpdate.After(delegate(FirstPersonItemHolder holder, bool _)
			{
				Pin(holder);
			});
			GameHooks.MeleeAttackDamage.Skip(((MeleeWeaponFirstPerson Weapon, MeleeWeaponDamageData Data, bool IsPush) _) => Active);
		}
	}

	private static void Force(FirstPersonItemHolder holder)
	{
		if (Active && !(holder == null) && !holder.WasCollected)
		{
			PlayerAgent owner = holder.m_owner;
			if (!(owner == null) && owner.IsLocallyOwned)
			{
				holder.ForceAimTrigger = _aiming;
			}
		}
	}

	private static void Pin(FirstPersonItemHolder holder)
	{
		if (!Active || !_have || holder == null || holder.WasCollected)
		{
			return;
		}
		PlayerAgent owner = holder.m_owner;
		if (owner == null || !owner.IsLocallyOwned)
		{
			return;
		}
		Transform transform = holder.transform;
		if (ReplayCamera.EyePose(out var position, out var turn))
		{
			transform.SetPositionAndRotation(position, turn);
		}
		else
		{
			transform.SetPositionAndRotation(_eye, _rotation);
		}
		holder.ForceAimTrigger = _aiming;
		if (!_aiming)
		{
			holder.ItemAimTrigger = false;
		}
		else
		{
			ItemEquippable wieldedItem = holder.WieldedItem;
			if ((object)wieldedItem != null && wieldedItem.AimingAllowed)
			{
				holder.ItemAimTrigger = true;
			}
		}
		Inertia(holder);
		FPSCamera fPSCamera = owner.FPSCamera;
		if (fPSCamera != null)
		{
			fPSCamera.m_lookInputMouse = _lookInput;
		}
	}

	internal static bool HoldsRecorded(PlayerInventoryBase inventory)
	{
		if ((int)inventory.WieldedSlot != _wanted)
		{
			return false;
		}
		int num = Recorded.LineIndex(_wanted);
		if (num >= 0)
		{
			if (num < _on.Length)
			{
				return _on[num];
			}
			return false;
		}
		int num2 = Array.IndexOf(ItemSlots, (InventorySlot)_wanted);
		if (num2 >= 0)
		{
			return _placed[num2] != 0;
		}
		return false;
	}

	internal static void Reset()
	{
		_settleUntil = 0f;
		_have = false;
		_wanted = -1;
		_lastWield = -1;
		_lastLocomotion = -1;
		_move = Move.None;
		_speed = 0f;
		_swing = 0;
		_charge = Charging.None;
		_cancelAtMs = -1L;
		LetGo();
		ClearItems();
		_walkInertia = 0f;
		_runInertia = 0f;
		_lookKnown = false;
		_lookInput = default(Vector2);
		FirstPersonItemHolder firstPersonItemHolder = Players.Local?.FPItemHolder;
		if (firstPersonItemHolder != null && !firstPersonItemHolder.WasCollected)
		{
			Inertia(firstPersonItemHolder);
		}
		if (_aiming)
		{
			_aiming = false;
			if (firstPersonItemHolder != null && !firstPersonItemHolder.WasCollected)
			{
				firstPersonItemHolder.ForceAimTrigger = false;
				firstPersonItemHolder.ItemAimTrigger = false;
			}
		}
		if (!_lamp)
		{
			return;
		}
		_lamp = false;
		try
		{
			Players.Local?.Inventory?.SetFlashlightEnabled(enabled: false, allowHelmetLight: true, playSound: false);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The first-person flashlight could not be put out: " + ex.Message);
		}
	}

	internal static void Forget()
	{
		Reset();
		_fire?.Dispose();
		_fire = null;
		_equipFor = -1;
		_keptFrom = "";
		_loadout = Array.Empty<string>();
		_on = Array.Empty<bool>();
		_unplaceable.Clear();
	}

	internal static bool Muzzle(int slot, out Vector3 muzzle)
	{
		muzzle = default(Vector3);
		if (!Active || (slot & 3) != (Replayer.Follow & 3))
		{
			return false;
		}
		PlayerAgent local = Players.Local;
		if (!(local == null) && !local.WasCollected)
		{
			PlayerInventoryBase inventory = local.Inventory;
			if ((object)inventory != null && HoldsRecorded(inventory))
			{
				Weapon weapon = inventory.WieldedItem?.TryCast<Weapon>();
				if (weapon == null || weapon.MuzzleAlign == null)
				{
					return false;
				}
				muzzle = weapon.MuzzleAlign.position;
				return true;
			}
		}
		return false;
	}

	internal static void Frame(Vector3 eye, Quaternion look, WorldState state, int follow, uint nowMs, IReadOnlyList<PlayerEntry> players, float seconds)
	{
		PlayerAgent local = Players.Local;
		if (local == null || local.WasCollected)
		{
			return;
		}
		_eye = eye;
		_rotation = look;
		_have = true;
		LookInput(local, look);
		byte[] array = state.PlayerStatus[follow & 3];
		PlayerLocomotion.PLOC_State locomotion = PlayerLocomotion.PLOC_State.Stand;
		int num = -1;
		if (array != null)
		{
			PayloadReader payloadReader = PayloadReader.Over(array);
			payloadReader.U();
			locomotion = (PlayerLocomotion.PLOC_State)payloadReader.U();
			num = (int)payloadReader.U();
		}
		_wanted = num;
		PlayerInventoryBase inventory = local.Inventory;
		Items(local, inventory, state.PlayerKits[follow & 3], num);
		if (num > 0 && (int)inventory.WieldedSlot != num && (Recorded.LineIndex(num) >= 0 || ItemIn(num)) && HawReplayFoundation.Frame.UnscaledTime >= _nextWield)
		{
			_nextWield = HawReplayFoundation.Frame.UnscaledTime + 0.1f;
			_lastWield = -1;
		}
		if (num >= 0 && num != _lastWield && !ItemMissing(num))
		{
			_lastWield = num;
			_move = Move.None;
			_swing = 0;
			Settle();
			try
			{
				local.Sync.WantsToWieldSlot((InventorySlot)num);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("The first-person view could not wield slot " + num + ": " + ex.Message);
			}
		}
		PlayerKit playerKit = state.PlayerKits[follow & 3];
		if (playerKit.Known && inventory.FlashlightEnabled != playerKit.Flashlight)
		{
			try
			{
				inventory.SetFlashlightEnabled(playerKit.Flashlight, allowHelmetLight: true, playSound: false);
				_lamp = playerKit.Flashlight;
			}
			catch (Exception ex2)
			{
				Plugin.Logger.ErrorOnce("The first-person flashlight could not be set: " + ex2.Message);
			}
		}
		Sway(local, state, follow, nowMs, locomotion, seconds);
		try
		{
			Charge(inventory, state, follow, nowMs);
		}
		catch (Exception ex3)
		{
			Plugin.Logger.ErrorOnce("The first-person melee charge could not be shown: " + ex3.Message);
		}
	}

	private static void LookInput(PlayerAgent local, Quaternion look)
	{
		Vector3 vector = look * Vec.Forward;
		float num = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
		float num2 = (0f - Mathf.Asin(Mathf.Clamp(vector.y, -1f, 1f))) * 57.29578f;
		Vector2 vector2 = (_lookKnown ? new Vector2(Mathf.DeltaAngle(_lastYaw, num), 0f - (num2 - _lastPitch)) : default(Vector2));
		_lookInput = ((Mathf.Abs(vector2.x) > 45f || Mathf.Abs(vector2.y) > 45f) ? default(Vector2) : vector2);
		_lastYaw = num;
		_lastPitch = num2;
		_lookKnown = true;
		FPSCamera fPSCamera = local.FPSCamera;
		if (fPSCamera != null)
		{
			fPSCamera.m_lookInputMouse = _lookInput;
		}
	}

	private static void Inertia(FirstPersonItemHolder holder)
	{
		holder.WalkInertia = _walkInertia;
		holder.RunInertia = _runInertia;
		holder.IsRunning = _runInertia > 0f;
	}

	private static void Sway(PlayerAgent local, WorldState state, int follow, uint nowMs, PlayerLocomotion.PLOC_State locomotion, float seconds)
	{
		bool aiming;
		PlayerGun gun;
		bool flag = (ReplayExtras.Aim(state, follow & 3, out aiming) ? aiming : (ReplayExtras.Gun(state, follow & 3, out gun) && gun.Aiming));
		if (flag != _aiming)
		{
			_aiming = flag;
		}
		FirstPersonItemHolder fPItemHolder = local.FPItemHolder;
		if (fPItemHolder == null || fPItemHolder.WasCollected)
		{
			return;
		}
		_speed = Mathf.Lerp(_speed, Vec.Length(Recorded.Velocity(state, follow & 3, nowMs)), 1f - Mathf.Exp((0f - seconds) / 0.12f));
		Move move = ((locomotion == PlayerLocomotion.PLOC_State.Run) ? Move.Run : ((!(_speed >= 0.3f)) ? Move.Idle : Move.Walk));
		if (((uint)((int)locomotion - 3) <= (uint)PlayerLocomotion.PLOC_State.Run || locomotion == PlayerLocomotion.PLOC_State.Downed) ? true : false)
		{
			move = Move.Idle;
		}
		_walkInertia = ((move == Move.Walk) ? Mathf.Clamp01(_speed / 2f) : 0f);
		_runInertia = ((move == Move.Run) ? 1f : 0f);
		Inertia(fPItemHolder);
		try
		{
			if (move != _move)
			{
				_move = move;
				switch (move)
				{
				case Move.Run:
					fPItemHolder.OnRunStart();
					break;
				case Move.Walk:
					fPItemHolder.OnWalkStart();
					break;
				default:
					fPItemHolder.OnIdleStart();
					break;
				}
			}
			if ((int)locomotion != _lastLocomotion)
			{
				switch (locomotion)
				{
				case PlayerLocomotion.PLOC_State.Jump:
					fPItemHolder.PlayJumpAnimation();
					break;
				case PlayerLocomotion.PLOC_State.Land:
					fPItemHolder.PlayLandAnimation();
					break;
				}
				_lastLocomotion = (int)locomotion;
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The first-person sway could not be driven: " + ex.Message);
		}
	}

	private static void Items(PlayerAgent local, PlayerInventoryBase inventory, PlayerKit kit, int wield)
	{
		PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
		if (localBackpack == null)
		{
			return;
		}
		float unscaledTime = HawReplayFoundation.Frame.UnscaledTime;
		for (int i = 0; i < ItemSlots.Length; i++)
		{
			InventorySlot inventorySlot = ItemSlots[i];
			uint num = ((wield == (int)inventorySlot && kit.Known) ? (i switch
			{
				1 => kit.ConsumableItem,
				0 => kit.PackItem,
				_ => kit.CarryItem,
			}) : 0u);
			if (_placed[i] == num)
			{
				_outAt[i] = 0f;
				continue;
			}
			if (_placed[i] != 0)
			{
				if (_outAt[i] == 0f)
				{
					_outAt[i] = unscaledTime;
				}
				if (num == 0 && inventory.WieldedSlot == inventorySlot && unscaledTime - _outAt[i] < 0.5f)
				{
					continue;
				}
				ClearItem(i);
				if (num == 0)
				{
					continue;
				}
			}
			if (!_unplaceable.Contains((i, num)))
			{
				PlaceItem(local, localBackpack, i, num);
			}
		}
	}

	private static void PlaceItem(PlayerAgent local, PlayerBackpack backpack, int i, uint item)
	{
		InventorySlot slot = ItemSlots[i];
		try
		{
			if (!ItemSpawnManager.ItemHasMode(item, ItemMode.FirstPerson))
			{
				_unplaceable.Add((i, item));
				Skipped.Note("an item in the viewed player's hands has no first-person form", "item " + item);
				return;
			}
			if (backpack.TryGetBackpackItem(slot, out var backpackItem) && backpackItem?.Instance != null)
			{
				PlayerBackpackManager.ClearLocalSlot(slot, sync: false);
			}
			BackpackItem backpackItem2 = backpack.SpawnAndEquipItem(item, slot, new pItemData
			{
				itemID_gearCRC = item,
				slot = slot
			});
			if (backpackItem2 == null || backpackItem2.Instance == null)
			{
				_unplaceable.Add((i, item));
				Skipped.Note("an item in the viewed player's hands could not be put in the first-person view", "item " + item);
				return;
			}
			local.Sync.SyncWieldBPItem(backpackItem2);
			_placed[i] = item;
			_lastWield = -1;
			Settle();
		}
		catch (Exception ex)
		{
			_unplaceable.Add((i, item));
			Plugin.Logger.ErrorOnce("The first-person view could not hold item " + item + ": " + ex.Message);
		}
	}

	private static bool ItemMissing(int wield)
	{
		int num = Array.IndexOf(ItemSlots, (InventorySlot)wield);
		if (num >= 0)
		{
			return _placed[num] == 0;
		}
		return false;
	}

	private static bool ItemIn(int wield)
	{
		int num = Array.IndexOf(ItemSlots, (InventorySlot)wield);
		if (num >= 0)
		{
			return _placed[num] != 0;
		}
		return false;
	}

	private static void ClearItem(int i)
	{
		_placed[i] = 0u;
		_outAt[i] = 0f;
		try
		{
			PlayerBackpackManager.ClearLocalSlot(ItemSlots[i], sync: false);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The first-person view could not let go of its item: " + ex.Message);
		}
	}

	private static void ClearItems()
	{
		for (int i = 0; i < _placed.Length; i++)
		{
			if (_placed[i] != 0)
			{
				ClearItem(i);
			}
		}
	}

	internal static void Keep(WorldState state, int follow, IReadOnlyList<PlayerEntry> players)
	{
		string text = Recorded.LoadoutOf(follow);
		if (text.Length == 0)
		{
			foreach (PlayerEntry player in players)
			{
				if ((player.Slot & 3) == (follow & 3))
				{
					text = player.Loadout;
				}
			}
		}
		if (_equipFor != follow || _keptFrom != text)
		{
			bool flag = _equipFor == follow;
			if (!flag)
			{
				_lastWield = -1;
				_asked = new float[4];
				_on = new bool[4];
				_loadout = new string[4];
			}
			_equipFor = follow;
			_keptFrom = text;
			string[] array = text.Split('\n');
			for (int i = 0; i < 4; i++)
			{
				string text2 = ((i < array.Length) ? Canonical(array[i]) : "");
				if (!flag || !(text2 == _loadout[i]))
				{
					_loadout[i] = text2;
					_on[i] = text2.Length == 0;
					_asked[i] = 0f;
				}
			}
		}
		float unscaledTime = HawReplayFoundation.Frame.UnscaledTime;
		for (int j = 0; j < 4; j++)
		{
			if (_on[j])
			{
				continue;
			}
			bool flag2 = Worn(j);
			if (!flag2 && _asked[j] > 0f && unscaledTime - _asked[j] > 20f)
			{
				Skipped.Note("the first-person view's gear did not arrive in " + 20f + " s", "slot " + Recorded.GearSlots[j]);
				flag2 = true;
			}
			if (flag2)
			{
				_on[j] = true;
				if (_lastWield == (int)Recorded.GearSlots[j])
				{
					_lastWield = -1;
				}
			}
		}
		if (unscaledTime < _nextEquip)
		{
			return;
		}
		int num = -1;
		byte[] array2 = state.PlayerStatus[follow & 3];
		if (array2 != null)
		{
			PayloadReader payloadReader = PayloadReader.Over(array2);
			payloadReader.U();
			payloadReader.U();
			num = Recorded.LineIndex((int)payloadReader.U());
		}
		for (int k = -1; k < 4; k++)
		{
			int num2 = ((k < 0) ? num : k);
			if (num2 < 0 || _on[num2] || _asked[num2] > 0f)
			{
				continue;
			}
			_nextEquip = unscaledTime + 0.1f;
			try
			{
				GearAssetReading gearAssetReading = HawReplayFoundation.Gear.EquipLocal(new GearIDRange(_loadout[num2]));
				if (gearAssetReading.Status == GearAssetStatus.Ready)
				{
					_asked[num2] = unscaledTime;
				}
				else if (gearAssetReading.Status != GearAssetStatus.Loading)
				{
					Skipped.Note("the first-person view could not equip gear", "slot " + Recorded.GearSlots[num2].ToString() + " of player " + follow + ": " + gearAssetReading.Detail);
					_on[num2] = true;
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("The first-person view could not read a loadout line: " + ex.Message);
				_on[num2] = true;
			}
		}
	}

	private static string Canonical(string line)
	{
		line = line.Trim();
		if (line.Length == 0)
		{
			return "";
		}
		try
		{
			return new GearIDRange(line).ToJSON().Replace("\n", " ");
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("A loadout line could not be read: " + ex.Message);
			return "";
		}
	}

	private static bool Worn(int line)
	{
		PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
		if (localBackpack != null && localBackpack.TryGetBackpackItem(Recorded.GearSlots[line], out var backpackItem) && backpackItem != null && backpackItem.Instance != null)
		{
			GearIDRange gearIDRange = backpackItem.GearIDRange;
			if (gearIDRange != null)
			{
				return gearIDRange.ToJSON().Replace("\n", " ") == _loadout[line];
			}
		}
		return false;
	}

	internal static void Event(Record record, int follow)
	{
		if (!Active)
		{
			return;
		}
		ushort eventType = record.EventType;
		if (((uint)(eventType - 11) > 1u && eventType != 30 && eventType != 52) || 1 == 0)
		{
			return;
		}
		PayloadReader payloadReader = new PayloadReader(record.Payload);
		if (((int)payloadReader.U() & 3) != (follow & 3))
		{
			return;
		}
		try
		{
			PlayerInventoryBase playerInventoryBase = Players.Local?.Inventory;
			ItemEquippable itemEquippable = playerInventoryBase?.WieldedItem;
			if (itemEquippable == null || !HoldsRecorded(playerInventoryBase))
			{
				return;
			}
			switch (record.EventType)
			{
			case 11:
				if (record.TimeMs != _shotMs || !(itemEquippable == _shotItem))
				{
					_shotMs = record.TimeMs;
					_shotItem = itemEquippable;
					itemEquippable.TriggerFireAnimationSequence();
					itemEquippable.TryCast<Weapon>()?.m_muzzleFlash?.Play();
				}
				break;
			case 12:
				Swing(itemEquippable, (int)payloadReader.U());
				break;
			case 52:
				Reload(itemEquippable);
				break;
			case 30:
				switch ((pGenericInteractAnimation.TypeEnum)(byte)payloadReader.U())
				{
				case pGenericInteractAnimation.TypeEnum.Reload:
					Reload(itemEquippable);
					break;
				case pGenericInteractAnimation.TypeEnum.MeleeShove:
					Swing(itemEquippable, 2);
					break;
				case pGenericInteractAnimation.TypeEnum.PlaceTripmine:
					itemEquippable.TriggerFireAnimationSequence();
					break;
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("A first-person animation could not play: " + ex.Message);
		}
	}

	private static void Reload(ItemEquippable item)
	{
		if (!item.IsReloading)
		{
			item.TryTriggerReloadAnimationSequence();
		}
	}

	private static void Swing(ItemEquippable item, int kind)
	{
		MeleeWeaponFirstPerson meleeWeaponFirstPerson = item.TryCast<MeleeWeaponFirstPerson>();
		if (meleeWeaponFirstPerson == null)
		{
			return;
		}
		if (kind == 0)
		{
			_left = (_swing++ & 1) == 0;
		}
		if (kind == 1)
		{
			_charge = Charging.Done;
			LetGo();
			if (meleeWeaponFirstPerson.CurrentState?.TryCast<MWS_AttackHeavy>() != null)
			{
				return;
			}
		}
		MeleeWeaponFirstPerson meleeWeaponFirstPerson2 = meleeWeaponFirstPerson;
		meleeWeaponFirstPerson2.ChangeState(kind switch
		{
			2 => eMeleeWeaponState.Push,
			1 => _left ? eMeleeWeaponState.AttackChargeReleaseLeft : eMeleeWeaponState.AttackChargeReleaseRight,
			_ => _left ? eMeleeWeaponState.AttackMissLeft : eMeleeWeaponState.AttackMissRight,
		});
	}

	private static void Charge(PlayerInventoryBase inventory, WorldState state, int follow, uint nowMs)
	{
		bool flag = ReplayExtras.MeleeCharging(state, follow & 3);
		MeleeWeaponFirstPerson meleeWeaponFirstPerson = ((!HoldsRecorded(inventory)) ? null : inventory.WieldedItem?.TryCast<MeleeWeaponFirstPerson>());
		if (meleeWeaponFirstPerson == null)
		{
			_charge = Charging.None;
			_cancelAtMs = -1L;
			LetGo();
		}
		else if (flag && _charge == Charging.None)
		{
			_charge = Charging.Up;
			_cancelAtMs = -1L;
			_left = (_swing++ & 1) == 0;
			(_fire ?? (_fire = InputLease.Take("NAinfini.ForgeReplay"))).Press(InputAction.Fire);
			_fireHeld = true;
			meleeWeaponFirstPerson.ChangeState(_left ? eMeleeWeaponState.AttackChargeUpLeft : eMeleeWeaponState.AttackChargeUpRight);
		}
		else if (!flag && _charge == Charging.Done)
		{
			_charge = Charging.None;
		}
		else if (!flag && _charge == Charging.Up)
		{
			if (_cancelAtMs < 0)
			{
				_cancelAtMs = (long)nowMs + 150L;
			}
			else if (nowMs >= _cancelAtMs || (long)nowMs + 150L < _cancelAtMs)
			{
				_charge = Charging.None;
				_cancelAtMs = -1L;
				LetGo();
				meleeWeaponFirstPerson.ChangeState(_left ? eMeleeWeaponState.CancelChargeToIdleLeft : eMeleeWeaponState.CancelChargeToIdleRight);
			}
		}
	}

	private static void LetGo()
	{
		if (_fireHeld)
		{
			_fireHeld = false;
			_fire?.Release(InputAction.Fire, requireConsumed: false);
		}
	}
}
