using System;
using System.Collections.Generic;
using GameData;
using Gear;
using Player;
using UnityEngine;

namespace ForgeReplay;

internal static class BodyRecorder
{
	private static readonly (int State, int Weight)[] Last = new(int, int)[36];

	private static readonly float[] LastTime = new float[36];

	private static readonly IntPtr[] Agents = new IntPtr[4];

	private static readonly Animator?[] Bodies = new Animator[4];

	internal static readonly int AimParameter = Animator.StringToHash("AimDownUp");

	private static readonly List<(ushort Kind, int Value)> Pending = new List<(ushort, int)>();

	private static readonly PayloadReader Reader = new PayloadReader();

	private static int _localSlot = -1;

	private static IntPtr _item;

	private static uint _itemAt;

	private static int _wield = -1;

	private static int _family = 0;

	private static int _left;

	private static int _right;

	private static MeleeAnimationSetDataBlock? _melee;

	private static bool _jumped;

	private static uint _downAt;

	private static uint _reviveUntil;

	private static uint _actionUntil;

	private static uint _recoilUntil;

	private static int _action;

	private static string? _idle;

	private static int _idleHash;

	private static int _idleCrouchHash;

	private static int _chargeHash;

	private static int _chargeCrouchHash;

	private static int _swingHash;

	private static int _swingCrouchHash;

	private static int _releaseHash;

	private static int _releaseCrouchHash;

	private static int _shoveHash;

	private static int _shoveCrouchHash;

	private static int _equipHash;

	internal static void Reset()
	{
		Array.Clear(Last);
		Array.Clear(LastTime);
		Array.Clear(Agents);
		Array.Clear(Bodies);
		Pending.Clear();
		_localSlot = -1;
		_item = IntPtr.Zero;
		_itemAt = 0u;
		_wield = -1;
		_family = 0;
		_left = (_right = 0);
		_melee = null;
		ReadMelee();
		_jumped = false;
		_downAt = (_reviveUntil = (_actionUntil = (_recoilUntil = 0u)));
		_action = 0;
	}

	internal static Animator? BodyOf(PlayerAgent agent, int slot)
	{
		if (Agents[slot] != agent.Pointer)
		{
			Agents[slot] = agent.Pointer;
			Bodies[slot] = agent.AnimatorBody;
		}
		return Bodies[slot];
	}

	private static void Write(int slot, int layer, int state, long startMs, int fadeMs, int weight)
	{
		Last[slot * 9 + layer] = (State: state, Weight: weight);
		ulong num = BodyStates.Key(slot, layer);
		Rec.Begin().U(num).S(state)
			.S(startMs)
			.U((ulong)fadeMs)
			.U((ulong)weight);
		Rec.EmitState(113, num, 0, 0);
	}

	internal static void Read(PlayerAgent agent, int slot, uint now)
	{
		Animator animator = BodyOf(agent, slot);
		if (animator == null)
		{
			return;
		}
		int[] recorded = BodyStates.Recorded;
		foreach (int num in recorded)
		{
			bool flag = animator.IsInTransition(num);
			AnimatorStateInfo animatorStateInfo = (flag ? animator.GetNextAnimatorStateInfo(num) : animator.GetCurrentAnimatorStateInfo(num));
			int shortNameHash = animatorStateInfo.shortNameHash;
			float normalizedTime = animatorStateInfo.normalizedTime;
			int num2 = Mathf.RoundToInt(animator.GetLayerWeight(num) * 10f);
			int num3 = slot * 9 + num;
			(int, int) tuple = Last[num3];
			bool flag2 = tuple.Item1 == shortNameHash && normalizedTime < LastTime[num3] - 0.05f;
			LastTime[num3] = normalizedTime;
			if (tuple.Item1 != shortNameHash || tuple.Item2 != num2 || flag2)
			{
				float num4 = (animatorStateInfo.loop ? (normalizedTime - MathF.Floor(normalizedTime)) : normalizedTime) * animatorStateInfo.length;
				Write(slot, num, shortNameHash, now - (long)(num4 * 1000f), (flag && (tuple.Item1 != shortNameHash || flag2)) ? 100 : 0, num2);
			}
		}
	}

	internal static void Note(ushort kind, ReadOnlySpan<byte> payload)
	{
		bool flag = _localSlot < 0;
		if (!flag)
		{
			bool flag2 = (((uint)(kind - 11) <= 1u || (uint)(kind - 30) <= 1u || kind == 63) ? true : false);
			flag = !flag2;
		}
		if (!flag)
		{
			PayloadReader payloadReader = Reader.Load(payload);
			if ((int)payloadReader.U() == _localSlot && Pending.Count < 64)
			{
				Pending.Add((kind, (int)((kind != 11) ? payloadReader.U() : 0)));
			}
		}
	}

	private static int Hash(string? name)
	{
		if (!string.IsNullOrEmpty(name))
		{
			return Animator.StringToHash(name);
		}
		return 0;
	}

	private static void ReadMelee()
	{
		MeleeAnimationSetDataBlock? melee = _melee;
		_idle = melee?.TPAnimHashIdle?.Name;
		_idleHash = Hash(_idle);
		_idleCrouchHash = Hash(melee?.TPAnimHashIdleCrouch?.Name);
		_chargeHash = Hash(melee?.TPAnimHashAttackLeftCharge?.Name);
		_chargeCrouchHash = Hash(melee?.TPAnimHashAttackLeftChargeCrouch?.Name);
		_swingHash = Hash(melee?.TPAnimHashAttackLeft?.Name);
		_swingCrouchHash = Hash(melee?.TPAnimHashAttackLeftCrouch?.Name);
		_releaseHash = Hash(melee?.TPAnimHashAttackLeftRelease?.Name);
		_releaseCrouchHash = Hash(melee?.TPAnimHashAttackLeftReleaseCrouch?.Name);
		_shoveHash = ((_idle != null) ? Hash(BodyStates.MeleeShove(_idle, crouched: false)) : 0);
		_shoveCrouchHash = ((_idle != null) ? Hash(BodyStates.MeleeShove(_idle, crouched: true)) : 0);
		_equipHash = ((_idle != null) ? Hash(BodyStates.MeleeEquip(_idle)) : 0);
	}

	internal static void Local(int slot, PlayerInventoryBase inventory, int locomotion, uint now)
	{
		_localSlot = slot;
		int wieldedSlot = (int)inventory.WieldedSlot;
		bool flag = wieldedSlot != _wield && _wield != -1;
		if (wieldedSlot != _wield || now - _itemAt >= 250)
		{
			_wield = wieldedSlot;
			_itemAt = now;
			ItemEquippable wieldedItem = inventory.WieldedItem;
			IntPtr intPtr = ((wieldedItem == null) ? IntPtr.Zero : wieldedItem.Pointer);
			if (intPtr != _item)
			{
				_item = intPtr;
				_family = (int)((!(wieldedItem == null)) ? wieldedItem.ThirdPersonFullbodyMovement : eFullbodyPlayerMovementSet.Rifle);
				_left = Hash(wieldedItem?.LeftHandGripAnim);
				_right = Hash(wieldedItem?.RightHandGripAnim);
				_melee = ((wieldedItem?.TryCast<MeleeWeaponFirstPerson>() == null) ? null : wieldedItem.MeleeAnimationData);
				ReadMelee();
			}
		}
		bool flag2 = locomotion == 1;
		string idle = _idle;
		switch (locomotion)
		{
		case 3:
			_jumped = true;
			break;
		default:
			_jumped = false;
			break;
		case 4:
			break;
		}
		bool num = locomotion == 7;
		if (num && _downAt == 0)
		{
			_downAt = Math.Max(1u, now);
		}
		if (!num && _downAt != 0)
		{
			_downAt = 0u;
			_reviveUntil = now + 2300;
		}
		int state2 = ((!num) ? ((now < _reviveUntil) ? BodyStates.Revive : BodyStates.FullBodyState(_family, locomotion, _jumped)) : ((now - _downAt < 2500) ? BodyStates.Dead : BodyStates.DeadIdle));
		Set(slot, 1, state2, 10, now, again: false);
		var (state3, weight) = BodyStates.Aim(_family);
		Set(slot, 4, state3, weight, now, again: false);
		bool again = false;
		if (flag)
		{
			Act((idle == null) ? BodyStates.EquipState(wieldedSlot) : _equipHash, (idle == null) ? 950 : 720);
		}
		foreach (var (num2, num3) in Pending)
		{
			switch (num2)
			{
			case 11:
				_recoilUntil = now + 320;
				break;
			case 31:
				Act(BodyStates.ThrowState(num3), (num3 == 2) ? 520 : 0);
				break;
			case 30:
				if (num3 == 7)
				{
					if (idle != null)
					{
						Act(flag2 ? _shoveCrouchHash : _shoveHash, 600);
					}
				}
				else
				{
					Act(BodyStates.InteractState(num3), BodyStates.InteractMs(num3));
				}
				break;
			case 63:
				if (_melee != null)
				{
					if (num3 != 0)
					{
						Act(flag2 ? _chargeCrouchHash : _chargeHash, 0);
					}
					else if (_actionUntil == 0)
					{
						_action = 0;
					}
				}
				break;
			case 12:
				if (_melee == null)
				{
					break;
				}
				switch (num3)
				{
				case 0:
					Act(flag2 ? _swingCrouchHash : _swingHash, 650);
					break;
				case 1:
					Act(flag2 ? _releaseCrouchHash : _releaseHash, 600);
					break;
				default:
					if (idle != null)
					{
						Act(flag2 ? _shoveCrouchHash : _shoveHash, 600);
					}
					break;
				}
				break;
			}
		}
		Pending.Clear();
		if (_actionUntil != 0 && now >= _actionUntil)
		{
			_action = 0;
			_actionUntil = 0u;
		}
		if (_action != 0)
		{
			Set(slot, 5, _action, 10, now, again);
		}
		else if (_melee != null)
		{
			Set(slot, 5, flag2 ? _idleCrouchHash : _idleHash, 10, now, again: false);
		}
		else
		{
			Set(slot, 5, BodyStates.UpperRest, 0, now, again: false);
		}
		Set(slot, 6, (now < _recoilUntil) ? BodyStates.Recoil : BodyStates.Empty, 10, now, again: false);
		Set(slot, 7, (_left != 0) ? _left : BodyStates.Empty, (_left != 0) ? 10 : 0, now, again: false);
		Set(slot, 8, (_right != 0) ? _right : BodyStates.Empty, (_right != 0) ? 10 : 0, now, again: false);
		void Act(int state, int holdMs)
		{
			if (state != 0)
			{
				_action = state;
				_actionUntil = ((holdMs != 0) ? (now + (uint)holdMs) : 0u);
				again = true;
			}
		}
	}

	private static void Set(int slot, int layer, int state, int weight, uint now, bool again)
	{
		if (state == 0)
		{
			return;
		}
		if (!again)
		{
			(int, int) tuple = Last[slot * 9 + layer];
			if (tuple.Item1 == state && tuple.Item2 == weight)
			{
				return;
			}
		}
		Write(slot, layer, state, now, 100, weight);
	}
}
