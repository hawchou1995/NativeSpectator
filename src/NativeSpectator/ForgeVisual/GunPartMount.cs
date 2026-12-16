using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using ForgeCore;
using Gear;
using Player;
using UnityEngine;

namespace ForgeVisual;

public sealed class GunPartMount
{
	private static readonly Dictionary<IntPtr, GunPartMount> ByHolder = new Dictionary<IntPtr, GunPartMount>();

	private static readonly List<GunPartMount> All = new List<GunPartMount>();

	private readonly GearPartHolder _holder;

	private readonly IntPtr _holderPointer;

	private readonly Transform _holderTransform;

	private readonly Transform _model;

	private readonly Transform? _muzzle;

	private readonly Transform? _sight;

	private readonly Transform? _leftProxy;

	private ItemEquippable? _weapon;

	private Transform? _nativeMuzzle;

	private Transform? _nativeSight;

	private Transform? _nativeLeft;

	private Transform? _weaponMuzzle;

	private Transform? _weaponSight;

	private Transform? _weaponLeft;

	private Transform? _syncLeft;

	private PlayerSyncIK? _sync;

	private Transform? _donorGrip;

	private Transform? _donorLeft;

	private GunFrame _gripRest;

	private GunFrame _leftRest;

	private GunFrame _targetRest;

	private bool Alive
	{
		get
		{
			if (_holder != null && !_holder.WasCollected && _model != null)
			{
				return !_model.WasCollected;
			}
			return false;
		}
	}

	private GunPartMount(GearPartHolder holder, Transform model, Transform? muzzle, Transform? sight, Transform? leftProxy)
	{
		_holder = holder;
		_holderPointer = holder.Pointer;
		_holderTransform = holder.transform;
		_model = model;
		_muzzle = muzzle;
		_sight = sight;
		_leftProxy = leftProxy;
	}

	public static GunPartMount? Of(GearPartHolder? holder)
	{
		if (holder == null || !ByHolder.TryGetValue(holder.Pointer, out GunPartMount value))
		{
			return null;
		}
		if (!value.Alive)
		{
			return null;
		}
		return value;
	}

	public static GunPartMount Create(GearPartHolder holder, Transform model, GunPartPoint points, string name)
	{
		if (holder == null || holder.WasCollected)
		{
			throw new ArgumentNullException("holder");
		}
		if (model == null)
		{
			throw new ArgumentNullException("model");
		}
		Of(holder)?.Release();
		ItemEquippable weapon = ForgeCore.Gear.ItemOf(holder);
		GunNodes gunNodes = GunNodes.Of(holder, weapon);
		if (gunNodes.RightHand == null || (points.LeftHand.HasValue && gunNodes.LeftHand == null) || (points.Muzzle.HasValue && gunNodes.Muzzle == null))
		{
			throw new InvalidDataException("The game gun has no node for the points of " + name + " (it is not assembled yet).");
		}
		Transform transform = GunMount.PlaceSocket(model, null, "muzzle", points.Muzzle, name);
		Transform transform2 = GunMount.PlaceSocket(model, null, "SightLook", points.Sight, name);
		if (transform != null)
		{
			transform.rotation = gunNodes.Muzzle.rotation;
		}
		if (transform2 != null && gunNodes.Sight != null)
		{
			transform2.rotation = gunNodes.Sight.rotation;
		}
		Transform transform3 = null;
		if (points.LeftHand.HasValue)
		{
			transform3 = new GameObject(name + ".LeftHandIK").transform;
			transform3.SetParent(holder.transform, worldPositionStays: false);
		}
		GunPartMount gunPartMount = new GunPartMount(holder, model, transform, transform2, transform3);
		System.Numerics.Vector3? leftHand = points.LeftHand;
		if (leftHand.HasValue)
		{
			System.Numerics.Vector3 valueOrDefault = leftHand.GetValueOrDefault();
			gunPartMount._donorGrip = gunNodes.RightHand;
			gunPartMount._donorLeft = gunNodes.LeftHand;
			gunPartMount._gripRest = GunMount.Frame(holder.transform, gunNodes.RightHand);
			gunPartMount._leftRest = GunMount.Frame(holder.transform, gunNodes.LeftHand);
			UnityEngine.Vector3 vector = holder.transform.InverseTransformPoint(model.TransformPoint(new UnityEngine.Vector3(valueOrDefault.X, valueOrDefault.Y, valueOrDefault.Z)));
			System.Numerics.Vector3 vector2 = GunHold.WristFromTouch(GunMount.Rules.LeftPalm, gunPartMount._leftRest.Rotation);
			gunPartMount._targetRest = new GunFrame(new System.Numerics.Vector3(vector.x, vector.y, vector.z) + vector2, gunPartMount._leftRest.Rotation);
		}
		gunPartMount.Capture(weapon);
		try
		{
			gunPartMount.Bind();
			gunPartMount.Step();
		}
		catch
		{
			gunPartMount.Restore();
			gunPartMount.DestroySockets();
			throw;
		}
		ByHolder[holder.Pointer] = gunPartMount;
		All.Add(gunPartMount);
		GunMount.Hook();
		return gunPartMount;
	}

	public void Release()
	{
		All.Remove(this);
		if (ByHolder.TryGetValue(_holderPointer, out GunPartMount value) && value == this)
		{
			ByHolder.Remove(_holderPointer);
		}
		if (_holder != null && !_holder.WasCollected)
		{
			Restore();
		}
		DestroySockets();
	}

	internal void Refresh()
	{
		ItemEquippable itemEquippable = ForgeCore.Gear.ItemOf(_holder);
		if (itemEquippable != _weapon)
		{
			Capture(itemEquippable);
		}
		if (_leftProxy != null)
		{
			Transform aLeftHand = _holder.m_aLeftHand;
			if (aLeftHand != null && aLeftHand != _leftProxy && aLeftHand != _donorLeft)
			{
				_donorLeft = aLeftHand;
				_nativeLeft = aLeftHand;
				_leftRest = GunMount.Frame(_holderTransform, aLeftHand);
			}
			if (_holder.m_aRightHand != null && _holder.m_aRightHand != _donorGrip)
			{
				_donorGrip = _holder.m_aRightHand;
				_gripRest = GunMount.Frame(_holderTransform, _donorGrip);
			}
		}
		Bind();
	}

	internal void Step()
	{
		if (!(_leftProxy == null) && !(_donorGrip == null) && !(_donorLeft == null))
		{
			Transform holderTransform = _holderTransform;
			Transform? leftProxy = _leftProxy;
			ref GunFrame gripRest = ref _gripRest;
			GunFrame currentGrip = GunMount.Frame(_holderTransform, _donorGrip);
			ref GunFrame leftRest = ref _leftRest;
			GunFrame currentHand = GunMount.Frame(_holderTransform, _donorLeft);
			GunFrame frame = GunPose.FollowHand(in gripRest, in currentGrip, in leftRest, in currentHand, in _targetRest);
			GunMount.ApplyFrame(holderTransform, leftProxy, in frame);
		}
	}

	internal static void TickAll()
	{
		for (int num = All.Count - 1; num >= 0; num--)
		{
			GunPartMount gunPartMount = All[num];
			if (!gunPartMount.Alive)
			{
				gunPartMount.Release();
			}
			else if (gunPartMount._weapon == null || !gunPartMount._weapon.IsFirstPerson)
			{
				gunPartMount.Step();
			}
		}
	}

	private void Capture(ItemEquippable? weapon)
	{
		_weapon = weapon;
		_nativeMuzzle = ((_holder.m_aMuzzle != _muzzle) ? _holder.m_aMuzzle : _nativeMuzzle);
		_nativeSight = ((_holder.m_aSightLook != _sight) ? _holder.m_aSightLook : _nativeSight);
		_nativeLeft = ((_holder.m_aLeftHand != _leftProxy) ? _holder.m_aLeftHand : _nativeLeft);
		if (weapon != null)
		{
			_weaponMuzzle = ((weapon.MuzzleAlign != _muzzle) ? weapon.MuzzleAlign : _weaponMuzzle);
			_weaponSight = ((weapon.SightLookAlign != _sight) ? weapon.SightLookAlign : _weaponSight);
			_weaponLeft = ((weapon.m_leftHandGripAlign != _leftProxy) ? weapon.m_leftHandGripAlign : _weaponLeft);
		}
	}

	private void Bind()
	{
		if (_muzzle != null)
		{
			_holder.m_aMuzzle = _muzzle;
		}
		if (_sight != null)
		{
			_holder.m_aSightLook = _sight;
		}
		if (_leftProxy != null)
		{
			_holder.m_aLeftHand = _leftProxy;
		}
		if (_weapon == null)
		{
			return;
		}
		if (_muzzle != null)
		{
			_weapon.MuzzleAlign = _muzzle;
		}
		if (_sight != null)
		{
			_weapon.SightLookAlign = _sight;
		}
		if (!(_leftProxy == null))
		{
			_weapon.m_leftHandGripAlign = _leftProxy;
			PlayerSyncIK playerSyncIK = GunMount.WieldedSyncIK(_weapon);
			if (playerSyncIK != null && playerSyncIK.m_leftArmSolver.target != _leftProxy)
			{
				_sync = playerSyncIK;
				_syncLeft = playerSyncIK.m_leftArmSolver.target;
				playerSyncIK.SetLeftArmTarget(_leftProxy);
			}
		}
	}

	private void Restore()
	{
		if (_muzzle != null && _holder.m_aMuzzle == _muzzle)
		{
			_holder.m_aMuzzle = Live(_nativeMuzzle);
		}
		if (_sight != null && _holder.m_aSightLook == _sight)
		{
			_holder.m_aSightLook = Live(_nativeSight);
		}
		if (_leftProxy != null && _holder.m_aLeftHand == _leftProxy)
		{
			_holder.m_aLeftHand = Live(_nativeLeft);
		}
		if (_weapon != null && !_weapon.WasCollected)
		{
			if (_muzzle != null && _weapon.MuzzleAlign == _muzzle)
			{
				_weapon.MuzzleAlign = Live(_weaponMuzzle);
			}
			if (_sight != null && _weapon.SightLookAlign == _sight)
			{
				_weapon.SightLookAlign = Live(_weaponSight);
			}
			if (_leftProxy != null && _weapon.m_leftHandGripAlign == _leftProxy)
			{
				_weapon.m_leftHandGripAlign = Live(_weaponLeft);
			}
		}
		if (_sync != null && !_sync.WasCollected && _sync.m_leftArmSolver != null && _sync.m_leftArmSolver.target == _leftProxy)
		{
			_sync.SetLeftArmTarget(Live(_syncLeft));
		}
	}

	private void DestroySockets()
	{
		Transform[] array = new Transform[3] { _muzzle, _sight, _leftProxy };
		foreach (Transform transform in array)
		{
			if (transform != null && !transform.WasCollected)
			{
				UnityEngine.Object.Destroy(transform.gameObject);
			}
		}
	}

	private static Transform Live(Transform? value)
	{
		if (!(value != null))
		{
			return null;
		}
		return value;
	}
}
