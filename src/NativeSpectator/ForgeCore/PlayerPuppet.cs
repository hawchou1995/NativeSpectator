using System;
using System.Collections.Generic;
using CullingSystem;
using Gear;
using Player;
using UnityEngine;

namespace ForgeCore;

public sealed class PlayerPuppet : IDisposable
{
	private readonly string _owner;

	private bool _disposed;

	private readonly float _speed;

	private readonly C_MovingCuller? _culler;

	private readonly AnimatorCullingMode _culling;

	private readonly PlayerAIBot? _bot;

	private readonly PlayerLocomotion _locomotion;

	private readonly PlayerSync _sync;

	private readonly Animator? _body;

	private readonly IntPtr _pointer;

	private readonly IntPtr _locomotionPointer;

	private InventorySlot _wielded;

	private bool _hasWielded;

	private float _nextWield;

	private const int BodyMoveLayer = 1;

	public const int LyingState = 83611764;

	private float _keepAt;

	private ItemEquippable? _heldItem;

	private PlayerLocomotion.PLOC_State _special;

	private const float LadderReach = 6f;

	private static LG_Ladder[]? _ladders;

	public PlayerAgent Agent { get; }

	public bool Held
	{
		get
		{
			if (!_disposed)
			{
				return !NativeObjects.Gone(Agent);
			}
			return false;
		}
	}

	public float Rate
	{
		set
		{
			if (Held && Agent.AnimatorBody != null)
			{
				Agent.AnimatorBody.speed = value;
			}
		}
	}

	public int Reentered { get; private set; }

	public bool IsEquipping
	{
		get
		{
			if (Held)
			{
				return (Agent.Inventory?.TryCast<PlayerInventorySynced>())?.IsEquiping ?? false;
			}
			return false;
		}
	}

	internal PlayerPuppet(PlayerAgent agent, string owner)
	{
		Agent = agent;
		_owner = owner;
		_speed = ((agent.AnimatorBody != null) ? agent.AnimatorBody.speed : 1f);
		_locomotion = agent.Locomotion;
		_sync = agent.Sync;
		_bot = agent.GetComponent<PlayerAIBot>();
		_body = agent.AnimatorBody;
		_culler = agent.GetComponentInChildren<C_MovingCuller>(includeInactive: true);
		if (_culler != null && _culler.Culler != null)
		{
			_culler.Culler.Hidable = false;
			_culler.Culler.Show();
		}
		if (agent.AnimatorBody != null)
		{
			_culling = agent.AnimatorBody.cullingMode;
			agent.AnimatorBody.cullingMode = AnimatorCullingMode.AlwaysAnimate;
		}
		PlayerManager.Current.DisableBotAI();
		Patches.Ensure("Puppets.MovementHold", typeof(PuppetMovementHook));
		_locomotionPointer = _locomotion.Pointer;
		PuppetMovementHook.Held.Add(_locomotionPointer);
		_pointer = agent.Pointer;
		Puppets.HeldPlayers.Add(_pointer);
		if (_locomotion.m_currentStateEnum == PlayerLocomotion.PLOC_State.InElevator)
		{
			_locomotion.ChangeState(PlayerLocomotion.PLOC_State.Stand);
		}
	}

	public void Drive(Vector3 position, Vector3 lookDirection, float forward, float right, float crouch)
	{
		if (!Held)
		{
			return;
		}
		_bot?.SetEnabled(state: false);
		if (_hasWielded && _heldItem == null && _special == PlayerLocomotion.PLOC_State.Stand && Frame.UnscaledTime >= _nextWield && Agent.Inventory != null)
		{
			_nextWield = Frame.UnscaledTime + 0.5f;
			if (!HoldsWielded())
			{
				_sync.WantsToWieldSlot(_wielded);
			}
		}
		if (_body != null && _special == PlayerLocomotion.PLOC_State.Stand)
		{
			_body.applyRootMotion = false;
			_body.enabled = true;
		}
		_locomotion.SyncedSetPosition(position);
		if (Vec.SqrLength(lookDirection) > 1E-06f)
		{
			_locomotion.SyncedSetRotation(Quaternion.LookRotation(new Vector3(lookDirection.x, 0f, lookDirection.z)));
			if (_special == PlayerLocomotion.PLOC_State.Stand)
			{
				pPlayerLocomotion locomotionData = _sync.m_locomotionData;
				locomotionData.LookDir.Value = lookDirection.normalized;
				_sync.m_locomotionData = locomotionData;
				_locomotion.UpdateLookDirAimSync(rotate: false);
			}
		}
		_locomotion.UpdateFullBodyAnimValue(forward, right);
		_locomotion.SetCrouch(crouch);
		Keep();
		if (_special == PlayerLocomotion.PLOC_State.Downed && _body != null && _body.GetCurrentAnimatorStateInfo(1).shortNameHash != 83611764)
		{
			LieDown();
		}
	}

	public void LieDown()
	{
		if (Held && _special == PlayerLocomotion.PLOC_State.Downed && !(_body == null))
		{
			_body.Play(83611764, 1, 1f);
			SettleWhilePaused();
		}
	}

	private void Keep()
	{
		if (_special != PlayerLocomotion.PLOC_State.Downed || _locomotion.m_currentStateEnum == _special || Frame.UnscaledTime < _keepAt)
		{
			return;
		}
		_keepAt = Frame.UnscaledTime + 0.5f;
		Reentered++;
		try
		{
			_locomotion.ChangeState(_special);
			LieDown();
			_bot?.SetEnabled(state: false);
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-enter-again", "A puppet player could not enter " + _special.ToString() + " again: " + ex);
		}
	}

	private bool HoldsWielded()
	{
		PlayerInventoryBase inventory = Agent.Inventory;
		if (inventory.WieldedSlot != _wielded)
		{
			return false;
		}
		ItemEquippable wieldedItem = inventory.WieldedItem;
		if (Agent.Owner == null || !PlayerBackpackManager.TryGetBackpack(Agent.Owner, out var backpack) || backpack == null || !backpack.TryGetBackpackItem(_wielded, out var backpackItem) || backpackItem?.Instance == null)
		{
			return true;
		}
		if (wieldedItem != null)
		{
			return wieldedItem.Pointer == backpackItem.Instance.Pointer;
		}
		return false;
	}

	public void Wield(InventorySlot slot)
	{
		if (Held)
		{
			_wielded = slot;
			_hasWielded = true;
			_sync.WantsToWieldSlot(slot);
		}
	}

	public void FinishEquip()
	{
		if (!Held)
		{
			return;
		}
		try
		{
			PlayerInventorySynced playerInventorySynced = Agent.Inventory?.TryCast<PlayerInventorySynced>();
			if ((object)playerInventorySynced != null && playerInventorySynced.IsEquiping)
			{
				playerInventorySynced.FinishOngoingAction();
			}
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-finish-equip", "A puppet player's equip could not be finished: " + ex);
		}
	}

	public bool HoldItem(ItemEquippable? item)
	{
		if (!Held)
		{
			return false;
		}
		if (item == null)
		{
			if (_heldItem == null)
			{
				return true;
			}
			_heldItem = null;
			if (_hasWielded)
			{
				_sync.WantsToWieldSlot(_wielded);
			}
			return true;
		}
		try
		{
			Agent.Inventory.SyncWieldItem(item);
			_heldItem = item;
			return true;
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-play", "A puppet player could not hold " + item.name + ": " + ex);
			return false;
		}
	}

	public void Flashlight(bool on)
	{
		if (!Held || Agent.Inventory == null || Agent.Inventory.FlashlightEnabled == on)
		{
			return;
		}
		try
		{
			Agent.Inventory.SetFlashlightEnabled(on, allowHelmetLight: true, playSound: false);
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-players-flashlight", "A puppet player's flashlight could not be set: " + ex);
		}
	}

	public void Interact(pGenericInteractAnimation.TypeEnum type)
	{
		if (!Held)
		{
			return;
		}
		try
		{
			Agent.Inventory.SyncGenericInteract(type);
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-play", "A puppet player could not play " + type.ToString() + ": " + ex);
		}
	}

	public bool MeleeSwing(bool charged)
	{
		if (!Held)
		{
			return false;
		}
		try
		{
			MeleeWeaponThirdPerson meleeWeaponThirdPerson = Agent.Inventory?.WieldedItem?.TryCast<MeleeWeaponThirdPerson>();
			if (meleeWeaponThirdPerson == null)
			{
				return false;
			}
			if (charged)
			{
				meleeWeaponThirdPerson.ReceiveClassItemSync(new PlayerInventoryBase.pSimpleItemSyncData
				{
					inAimMode = true
				});
			}
			meleeWeaponThirdPerson.ReceiveClassItemSync(new PlayerInventoryBase.pSimpleItemSyncData
			{
				inFireMode = true
			});
			return true;
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-swing-melee", "A puppet player could not swing its melee weapon: " + ex);
			return false;
		}
	}

	public void MeleeCharge()
	{
		if (!Held)
		{
			return;
		}
		try
		{
			Agent.Inventory?.WieldedItem?.TryCast<MeleeWeaponThirdPerson>()?.ReceiveClassItemSync(new PlayerInventoryBase.pSimpleItemSyncData
			{
				inAimMode = true
			});
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-charge-melee", "A puppet player could not charge its melee weapon: " + ex);
		}
	}

	public void Say(uint eventId, uint seed, uint inDialog, uint startDialog, uint subtitle)
	{
		if (!Held || Agent.Voice == null)
		{
			return;
		}
		try
		{
			Agent.Voice.SayLine(eventId, seed, inDialog, startDialog, subtitle);
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-say-line", "A puppet player could not say a line: " + ex);
		}
	}

	public void Throw(pPlayerThrowStatus.StatusEnum status)
	{
		if (!Held)
		{
			return;
		}
		try
		{
			Agent.Inventory.SyncThrowState(status);
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-play-throw", "A puppet player could not play a throw: " + ex);
		}
	}

	public bool MuzzleFlash(out Vector3 muzzle)
	{
		muzzle = Agent.Position;
		if (!Held)
		{
			return false;
		}
		try
		{
			Weapon weapon = Agent.Inventory.WieldedItem?.TryCast<Weapon>();
			if (weapon == null || weapon.m_muzzleFlash == null)
			{
				return false;
			}
			weapon.m_muzzleFlash.Play();
			if (weapon.MuzzleAlign != null)
			{
				muzzle = weapon.MuzzleAlign.position;
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-players-muzzle-flash", "A puppet player's muzzle flash could not play: " + ex);
			return false;
		}
	}

	private void SettleWhilePaused()
	{
		Animator animatorBody = Agent.AnimatorBody;
		if (!(animatorBody == null) && animatorBody.speed == 0f)
		{
			animatorBody.speed = 1f;
			animatorBody.Update(3f);
			animatorBody.speed = 0f;
		}
	}

	public void State(PlayerLocomotion.PLOC_State state)
	{
		if (!Held || state == _special)
		{
			return;
		}
		bool flag = _special == PlayerLocomotion.PLOC_State.Downed;
		_special = state;
		try
		{
			if (state != PlayerLocomotion.PLOC_State.ClimbLadder)
			{
				_locomotion.ChangeState(state);
			}
			else
			{
				LG_Ladder lG_Ladder = NearestLadder(Agent.Position);
				if ((object)lG_Ladder == null)
				{
					Log.For(_owner).ErrorOnce("A puppet player could not climb: the level has no ladder within " + 6f + " m of it.");
					_special = PlayerLocomotion.PLOC_State.Stand;
					return;
				}
				_sync.IncomingClimbLadder(new pPlayerClimbLadder
				{
					LadderID = lG_Ladder.SyncID
				});
			}
			_bot?.SetEnabled(state: false);
			if (flag && _hasWielded)
			{
				_sync.WantsToWieldSlot(_wielded);
			}
			SettleWhilePaused();
		}
		catch (Exception ex)
		{
			Log.For(_owner).ErrorOnce("core-puppet-player-could-not-enter", "A puppet player could not enter " + state.ToString() + ": " + ex);
		}
	}

	private static LG_Ladder? NearestLadder(Vector3 at)
	{
		LG_Ladder result = null;
		float num = 36f;
		LG_Ladder[] array = LevelLadders();
		foreach (LG_Ladder lG_Ladder in array)
		{
			if (NativeObjects.Gone(lG_Ladder))
			{
				_ladders = null;
				continue;
			}
			Vector3 v = lG_Ladder.transform.position - at;
			v.y = 0f;
			if (Vec.SqrLength(v) < num)
			{
				num = Vec.SqrLength(v);
				result = lG_Ladder;
			}
		}
		return result;
	}

	private static LG_Ladder[] LevelLadders()
	{
		if (_ladders == null)
		{
			GameEvents.LevelEnded -= ForgetLadders;
			GameEvents.LevelEnded += ForgetLadders;
			List<LG_Ladder> list = new List<LG_Ladder>();
			foreach (LG_Ladder item in UnityEngine.Object.FindObjectsOfType<LG_Ladder>())
			{
				if (item != null && !item.m_enemyClimbingOnly)
				{
					list.Add(item);
				}
			}
			_ladders = list.ToArray();
		}
		return _ladders;
	}

	private static void ForgetLadders()
	{
		_ladders = null;
	}

	public void Dispose()
	{
		if (Held && Agent.AnimatorBody != null)
		{
			Agent.AnimatorBody.speed = _speed;
			Agent.AnimatorBody.cullingMode = _culling;
		}
		if (Held && _culler != null && _culler.Culler != null)
		{
			_culler.Culler.Hidable = true;
		}
		PuppetMovementHook.Held.Remove(_locomotionPointer);
		Puppets.HeldPlayers.Remove(_pointer);
		_disposed = true;
	}
}
