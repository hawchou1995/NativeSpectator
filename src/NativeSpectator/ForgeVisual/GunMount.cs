using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using ForgeCore;
using GameData;
using Gear;
using Player;
using RootMotion.FinalIK;
using UnityEngine;

namespace ForgeVisual;

public sealed class GunMount
{
	private sealed class Bindings
	{
		internal Transform? Right;

		internal Transform? Left;

		internal Transform? Muzzle;

		internal Transform? Sight;

		internal Transform? Shell;

		internal Transform? Flashlight;

		internal ItemEquippable? Weapon;

		internal Transform? WeaponRight;

		internal Transform? WeaponLeft;

		internal Transform? WeaponMuzzle;

		internal Transform? WeaponSight;

		internal PlayerSyncIK? SyncIK;

		internal Transform? SyncLeftTarget;

		internal Transform? SyncProxy;

		internal bool WritesAttempted;
	}

	public const int FirstPersonLayer = 12;

	private static readonly List<GunMount> All = new List<GunMount>();

	private static readonly Dictionary<IntPtr, GunMount> ByHolder = new Dictionary<IntPtr, GunMount>();

	private static bool _hooked;

	private static IntPtr _heldItem;

	private static IntPtr _inHands;

	private static GunMount? _held;

	private const string HoldKey = "ForgeVisual.GunMount";

	private static GunHoldRules? _rules;

	private readonly GearPartHolder _holder;

	private readonly IntPtr _holderPointer;

	private readonly Transform _holderTransform;

	private readonly GunMountOptions _options;

	private readonly GameObject _modelObject;

	private readonly Transform _model;

	private readonly Transform _rightProxy;

	private readonly Transform _leftProxy;

	private readonly Transform? _muzzle;

	private readonly Transform? _sight;

	private Transform? _shell;

	private Transform? _flashlight;

	private readonly List<(Transform Part, Transform Node, GunFrame NodeRest, GunFrame PartRest)> _followers = new List<(Transform, Transform, GunFrame, GunFrame)>();

	private readonly int _worldLayer;

	private readonly List<Renderer> _hidden = new List<Renderer>();

	private readonly List<(Animator Animator, AnimatorCullingMode Mode)> _animators = new List<(Animator, AnimatorCullingMode)>();

	private HeldSurfaces? _surfaces;

	private ItemEquippable? _owner;

	private Bindings _native;

	private Transform _donorGrip;

	private Transform _donorLeft;

	private Transform? _donorMagazine;

	private Transform? _magazine;

	private Transform? _sightPart;

	private int _sightLookFov;

	private GameObject? _magazineObject;

	private GunFrame _gripRest;

	private GunFrame _leftRest;

	private GunFrame _rightTargetRest;

	private GunFrame _leftTargetRest;

	private GunFrame _modelRest;

	private GunFrame _magazineNodeRest;

	private GunFrame _magazineRest;

	private GunHoldResult _hold;

	private int _viewLayer = -1;

	private float _hipSince = -1f;

	private float _nodesLostSince = -1f;

	private const float NodeLossGraceSeconds = 3f;

	private const float HipSettleSeconds = 1.5f;

	private const float SameViewMetres = 3f;

	private bool _boundFirstPerson;

	private bool _magazineVisible;

	private bool _reachRead;

	private bool _inHand;

	private IntPtr _missItem;

	public static GunHoldRules Rules => _rules ?? (_rules = ReadRules());

	public static IntPtr HeldItem
	{
		get
		{
			Hook();
			return _inHands;
		}
	}

	private bool FirstPerson
	{
		get
		{
			if (!_inHand)
			{
				if (_owner != null)
				{
					return _owner.IsFirstPerson;
				}
				return false;
			}
			return true;
		}
	}

	public Transform Model => _model;

	public float Scale => _hold.Scale;

	public GunHoldResult Hold => _hold;

	public bool Alive
	{
		get
		{
			if (_holder != null && !_holder.WasCollected && _model != null && !_model.WasCollected && _rightProxy != null && !_rightProxy.WasCollected && _leftProxy != null)
			{
				return !_leftProxy.WasCollected;
			}
			return false;
		}
	}

	public static event Action<GearPartHolder>? Mounting;

	private static GunHoldRules ReadRules()
	{
		using Stream stream = typeof(GunMount).Assembly.GetManifestResourceStream("ForgeVisual.Data.gun-hold.json") ?? throw new InvalidDataException("ForgeVisual is built without Data/gun-hold.json.");
		using StreamReader streamReader = new StreamReader(stream);
		return GunHoldRules.Parse(streamReader.ReadToEnd());
	}

	private GunMount(GearPartHolder holder, GunMountOptions options, GameObject model, Transform rightProxy, Transform leftProxy, Transform? muzzle, Transform? sight, int worldLayer, Transform donorGrip, Transform donorLeft)
	{
		_holder = holder;
		_holderPointer = holder.Pointer;
		_holderTransform = holder.transform;
		_options = options;
		_modelObject = model;
		_model = model.transform;
		_rightProxy = rightProxy;
		_leftProxy = leftProxy;
		_muzzle = muzzle;
		_sight = sight;
		_worldLayer = worldLayer;
		_donorGrip = donorGrip;
		_donorLeft = donorLeft;
		_magazineVisible = options.MagazineVisible;
	}

	internal bool IsHiddenPart(Transform part)
	{
		if (part.IsChildOf(_holderTransform) && !part.IsChildOf(_model))
		{
			if (!(_magazine == null))
			{
				return !part.IsChildOf(_magazine);
			}
			return true;
		}
		return false;
	}

	public static void SetHandShapes(GearPartHolder holder, string? left, string? right)
	{
		if (holder == null || holder.WasCollected)
		{
			throw new ArgumentNullException("holder");
		}
		if (string.IsNullOrEmpty(left) && string.IsNullOrEmpty(right))
		{
			return;
		}
		if (!string.IsNullOrEmpty(left))
		{
			holder.m_animLeftHand = left;
		}
		if (!string.IsNullOrEmpty(right))
		{
			holder.m_animRightHand = right;
		}
		ItemEquippable itemEquippable = ForgeCore.Gear.ItemOf(holder);
		if (!(itemEquippable == null) && itemEquippable.IsFirstPerson && !(itemEquippable.Owner == null))
		{
			FirstPersonItemHolder fPItemHolder = itemEquippable.Owner.FPItemHolder;
			if (!(fPItemHolder == null) && !(fPItemHolder.WieldedItem == null) && !(fPItemHolder.WieldedItem.Pointer != itemEquippable.Pointer) && !(fPItemHolder.FPSArms == null) && itemEquippable.Owner.Inventory != null)
			{
				itemEquippable.Owner.Inventory.PlayAnimationsForWieldedItem();
			}
		}
	}

	public void FollowNode(Transform part, Transform node)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		part.SetParent(_model, worldPositionStays: false);
		_followers.Add((part, node, Frame(_holderTransform, node), Frame(_holderTransform, part)));
		_surfaces = null;
		_viewLayer = -1;
		RefreshView();
	}

	public static GunMount? Of(GearPartHolder? holder)
	{
		if (holder == null || !ByHolder.TryGetValue(holder.Pointer, out GunMount value))
		{
			return null;
		}
		if (!value.Alive)
		{
			return null;
		}
		return value;
	}

	public static GunMount Create(GearPartHolder holder, GameObject prefab, GunMountOptions options)
	{
		if (holder == null || holder.WasCollected)
		{
			throw new ArgumentNullException("holder");
		}
		if (prefab == null)
		{
			throw new ArgumentNullException("prefab");
		}
		if (options == null)
		{
			throw new ArgumentNullException("options");
		}
		try
		{
			GunMount.Mounting?.Invoke(holder);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-gun-look-failed", "a package could not give a gun's look back before its model was mounted: " + ex);
		}
		Prune();
		Bindings bindings = Capture(holder, null);
		GunNodes gunNodes = GunNodes.Of(holder, bindings.Weapon);
		Transform rightHand = gunNodes.RightHand;
		Transform leftHand = gunNodes.LeftHand;
		Transform muzzle = gunNodes.Muzzle;
		if (rightHand == null || leftHand == null || muzzle == null)
		{
			throw new InvalidDataException("The game gun has no hand or muzzle node for " + options.Name + " (it is not assembled yet).");
		}
		GunHoldRules rules = Rules;
		int layer = holder.gameObject.layer;
		if (holder.ReceiverPart != null)
		{
			MeshRenderer componentInChildren = holder.ReceiverPart.GetComponentInChildren<MeshRenderer>(includeInactive: true);
			if (componentInChildren != null)
			{
				layer = componentInChildren.gameObject.layer;
			}
		}
		Transform transform = null;
		Transform transform2 = null;
		GunMount mount = null;
		bool flag = false;
		GameObject instance;
		if (options.Adopt)
		{
			instance = prefab;
			instance.transform.SetParent(holder.transform, worldPositionStays: false);
		}
		else
		{
			instance = UnityEngine.Object.Instantiate(prefab, holder.transform);
		}
		try
		{
			instance.name = options.Name;
			Transform transform3 = instance.transform;
			UnityEngine.Quaternion quaternion = UnityEngine.Quaternion.LookRotation(muzzle.forward, holder.transform.up);
			transform3.rotation = quaternion * options.Front;
			GunSockets gunSockets = options.Sockets(transform3);
			GunGripEntry grip = null;
			if (options.Grips != null && options.Grips.TryGet(options.Adopt ? options.Name : prefab.name, out GunGripEntry entry))
			{
				if (!rules.Presets.ContainsKey(entry.Preset))
				{
					throw new InvalidDataException("The grip table row of " + options.Name + " names hold preset " + entry.Preset + ", which ForgeVisual does not have.");
				}
				grip = entry;
				gunSockets.Muzzle = PlaceSocket(transform3, gunSockets.Muzzle, "muzzle", entry.Muzzle, options.Name);
				gunSockets.Sight = PlaceSocket(transform3, gunSockets.Sight, "SightLook", entry.Sight, options.Name);
				gunSockets.ShellEject = PlaceSocket(transform3, gunSockets.ShellEject, "ShellEject", entry.ShellEject, options.Name);
				gunSockets.Flashlight = PlaceSocket(transform3, gunSockets.Flashlight, "Flashlight", entry.Flashlight, options.Name);
			}
			GameObject gameObject = null;
			SightKind sightKind = null;
			if (options.Sights != null && options.Sights.TryGet(prefab.name, out GunSightFit fit))
			{
				gameObject = Sights.Attach(transform3, gunSockets, fit, options.Front, options.Name, out SightKind kind);
				if (gameObject != null)
				{
					sightKind = kind;
				}
			}
			GunHoldResult hold = Seat(transform3, holder.transform, gunNodes, gunSockets, grip, options, rules);
			if (gunSockets.Muzzle != null)
			{
				gunSockets.Muzzle.rotation = quaternion;
			}
			if (gunSockets.Sight != null)
			{
				gunSockets.Sight.rotation = quaternion;
			}
			if (gunSockets.ShellEject != null && gunNodes.ShellEject != null)
			{
				gunSockets.ShellEject.rotation = gunNodes.ShellEject.rotation;
			}
			if (gunSockets.Flashlight != null && gunNodes.Flashlight != null)
			{
				gunSockets.Flashlight.rotation = gunNodes.Flashlight.rotation;
			}
			transform = CreateProxy(holder.transform, options.Name + ".RightHandIK");
			transform2 = CreateProxy(holder.transform, options.Name + ".LeftHandIK");
			mount = new GunMount(holder, options, instance, transform, transform2, gunSockets.Muzzle, gunSockets.Sight, layer, rightHand, leftHand)
			{
				_owner = bindings.Weapon,
				_native = bindings,
				_shell = gunSockets.ShellEject,
				_flashlight = gunSockets.Flashlight,
				_donorMagazine = gunNodes.Magazine,
				_hold = hold,
				_gripRest = Frame(holder.transform, rightHand),
				_modelRest = Frame(holder.transform, transform3),
				_leftRest = Frame(holder.transform, leftHand),
				_rightTargetRest = hold.Right,
				_leftTargetRest = hold.Left,
				_sightPart = ((gameObject != null) ? gameObject.transform : null),
				_sightLookFov = ((sightKind != null) ? GunHold.SightLookFov(sightKind.Magnification, rules) : 0)
			};
			mount._magazine = gunSockets.Magazine;
			if (gunSockets.Magazine != null && gunNodes.Magazine != null)
			{
				mount._magazineNodeRest = Frame(holder.transform, gunNodes.Magazine);
				mount._magazineRest = Frame(holder.transform, gunSockets.Magazine);
				gunSockets.Magazine.SetParent(holder.transform, worldPositionStays: true);
				mount._magazineObject = gunSockets.Magazine.gameObject;
				mount._magazineObject.SetActive(options.MagazineVisible);
			}
			mount.RefreshView();
			mount.Follow();
			mount.BindChecked(bindings);
			instance.SetActive(value: true);
			flag = true;
			mount.KeepDonorAnimating();
			mount.HideDonor();
			All.Add(mount);
			ByHolder[holder.Pointer] = mount;
			_heldItem = IntPtr.Zero;
			Hook();
			return mount;
		}
		catch (Exception item)
		{
			List<Exception> list = new List<Exception>();
			if (bindings.WritesAttempted)
			{
				RestoreBindings(holder, bindings, list);
			}
			if (mount != null)
			{
				if (flag)
				{
					mount.ShowDonor(list);
				}
				if (mount._magazineObject != null)
				{
					Attempt(delegate
					{
						UnityEngine.Object.Destroy(mount._magazineObject);
					}, list);
				}
			}
			DestroyProxy(transform, list);
			DestroyProxy(transform2, list);
			Attempt(delegate
			{
				instance.SetActive(value: false);
			}, list);
			if (!options.Adopt)
			{
				Attempt(delegate
				{
					instance.transform.SetParent(null, worldPositionStays: true);
				}, list);
				Attempt(delegate
				{
					UnityEngine.Object.Destroy(instance);
				}, list);
			}
			if (list.Count == 0)
			{
				throw;
			}
			list.Insert(0, item);
			throw new AggregateException("The gun model mount failed and its rollback was incomplete.", list);
		}
	}

	internal static void Hook()
	{
		if (!_hooked)
		{
			_hooked = true;
			GameHooks.FirstPersonHolderLateUpdate.Before(BeforeHolderLateUpdate);
			GameHooks.MagazineVisibility.After(delegate((BulletWeapon Weapon, bool Visible) call, bool _)
			{
				Of(call.Weapon.GearPartHolder)?.SetMagazineVisible(call.Visible);
			});
			GameHooks.GearPartsSpawned.After(delegate(GearPartHolder parts, bool _)
			{
				LookAgain(parts);
			});
			GameHooks.BulletWeaponWielded.After(delegate(BulletWeapon weapon, bool _)
			{
				LookAgain(weapon.GearPartHolder);
			});
		}
	}

	public void Refresh()
	{
		GearPartHolder holder = _holder;
		ItemEquippable itemEquippable = ForgeCore.Gear.ItemOf(holder);
		if (_owner != itemEquippable)
		{
			_boundFirstPerson = false;
		}
		_owner = itemEquippable;
		Transform transform = holder.m_aRightHand;
		Transform transform2 = holder.m_aLeftHand;
		Transform aMag = holder.m_aMag;
		if (IsProxy(transform, _rightProxy))
		{
			transform = _donorGrip;
		}
		if (IsProxy(transform2, _leftProxy))
		{
			transform2 = _donorLeft;
		}
		if ((object)transform2 == null)
		{
			transform2 = ((itemEquippable != null) ? itemEquippable.m_leftHandGripAlign : null);
			if (IsProxy(transform2, _leftProxy))
			{
				transform2 = _donorLeft;
			}
		}
		bool flag = transform != _donorGrip || transform2 != _donorLeft || aMag != _donorMagazine;
		if (transform == null || transform2 == null)
		{
			float unscaledTime = ForgeCore.Frame.UnscaledTime;
			if (_nodesLostSince < 0f)
			{
				_nodesLostSince = unscaledTime;
			}
			if (!(unscaledTime - _nodesLostSince < 3f))
			{
				throw new InvalidDataException("The game gun lost a hand node of " + _options.Name + " (right " + ((transform == null) ? "missing" : "present") + ", left " + ((transform2 == null) ? "missing" : "present") + ", owner " + ((itemEquippable == null) ? "missing" : "present") + ").");
			}
			return;
		}
		_nodesLostSince = -1f;
		if (transform != _donorGrip)
		{
			GunFrame currentParent = Frame(_holderTransform, transform);
			_modelRest = GunPose.Follow(in _gripRest, in currentParent, in _modelRest);
			_rightTargetRest = GunPose.Follow(in _gripRest, in currentParent, in _rightTargetRest);
			_leftTargetRest = GunPose.Follow(in _gripRest, in currentParent, in _leftTargetRest);
			_magazineRest = GunPose.Follow(in _gripRest, in currentParent, in _magazineRest);
			_gripRest = currentParent;
		}
		if (transform2 != _donorLeft)
		{
			_leftRest = Frame(_holderTransform, transform2);
		}
		if (aMag != _donorMagazine && aMag != null)
		{
			_magazineNodeRest = Frame(_holderTransform, aMag);
		}
		_donorGrip = transform;
		_donorLeft = transform2;
		_donorMagazine = aMag;
		if (_magazineObject != null)
		{
			_magazineObject.SetActive(_magazineVisible || aMag == null);
		}
		HideDonor();
		if (flag)
		{
			KeepDonorAnimating();
			Follow();
		}
		RefreshView();
		ItemEquippable owner = _owner;
		PlayerSyncIK playerSyncIK = WieldedSyncIK(owner);
		if (flag || !(holder.m_aRightHand == _rightProxy) || !(holder.m_aLeftHand == _leftProxy) || !Points(holder.m_aMuzzle, _muzzle) || !Points(holder.m_aSightLook, _sight) || !Points(holder.m_aShellEject, _shell) || !Points(holder.m_aFlashlight, _flashlight) || (!(owner == null) && (!(owner.m_rightHandGripAlign == _rightProxy) || !(owner.m_leftHandGripAlign == _leftProxy) || !Held(owner) || !Points(owner.MuzzleAlign, _muzzle) || !Points(owner.SightLookAlign, _sight) || (FirstPerson && !_boundFirstPerson))) || (!(playerSyncIK == null) && !IsProxy(playerSyncIK.m_leftArmSolver.target, _leftProxy)))
		{
			Bind();
		}
	}

	public void SetMagazineVisible(bool visible)
	{
		if (!(_magazineObject == null) && _magazineVisible != visible)
		{
			_magazineVisible = visible;
			_magazineObject.SetActive(visible || _donorMagazine == null);
		}
	}

	private static bool Points(Transform? node, Transform? socket)
	{
		if (!(socket == null))
		{
			return node == socket;
		}
		return true;
	}

	private bool Held(ItemEquippable weapon)
	{
		return HeldSettings.Wears(weapon, "ForgeVisual.GunMount");
	}

	private void ApplyHold(ItemEquippable weapon)
	{
		HeldSettings.Wear(weapon, "ForgeVisual.GunMount", delegate(ItemFPSSettingsDataBlock original, ItemFPSSettingsDataBlock copy)
		{
			GunHoldRules rules = Rules;
			UnityEngine.Vector3 vector = new UnityEngine.Vector3(rules.Hold.X, rules.Hold.Y, rules.Hold.Z);
			copy.localPosHip = original.localPosHip + vector;
			copy.localPosRelaxed = original.localPosRelaxed + vector;
			copy.ItemCameraFOVDefault = GunHold.HipItemFov(original.ItemCameraFOVDefault, rules);
		}, 0, _sightLookFov);
	}

	private void ReadReach(FirstPersonItemHolder holder)
	{
		if (_reachRead)
		{
			return;
		}
		PlayerFPSBody fPSArms = holder.FPSArms;
		if (fPSArms == null || holder.m_currentState != FPItemStateName.Hip || holder.ItemAimTrigger)
		{
			_hipSince = -1f;
			return;
		}
		float gameTime = ForgeCore.Frame.GameTime;
		if (_hipSince < 0f)
		{
			_hipSince = gameTime;
		}
		GunHoldRules rules;
		UnityEngine.Vector3 origin;
		if (!(gameTime - _hipSince < 1.5f))
		{
			rules = Rules;
			origin = holder.transform.position;
			if (!Together(fPSArms.m_leftHandIK, _leftProxy, _donorLeft) || !Together(fPSArms.m_rightHandIK, _rightProxy, _donorGrip))
			{
				_hipSince = -1f;
				return;
			}
			_reachRead = true;
			One(fPSArms.m_leftHandIK, _leftProxy, pull: true);
			One(fPSArms.m_rightHandIK, _rightProxy, pull: false);
		}
		static System.Numerics.Vector3 Numeric(UnityEngine.Vector3 value)
		{
			return new System.Numerics.Vector3(value.x, value.y, value.z);
		}
		void One(LimbIK ik, Transform target, bool pull)
		{
			if (!(ik == null))
			{
				Transform transform = ik.solver?.bone1?.transform;
				if (!(transform == null))
				{
					float num = UnityEngine.Vector3.Distance(transform.position, target.position);
					if (GunHold.Reach(num, rules) == GunReach.Out)
					{
						if (pull)
						{
							UnityEngine.Vector3 value2 = ((_muzzle != null) ? _muzzle.forward : _model.forward);
							System.Numerics.Vector3 vector = GunHold.IntoReach(Numeric(transform.position), Numeric(target.position), Numeric(value2), rules);
							UnityEngine.Vector3 vector2 = new UnityEngine.Vector3(vector.X, vector.Y, vector.Z) - target.position;
							if (vector2.sqrMagnitude > 0f)
							{
								UnityEngine.Vector3 vector3 = _holderTransform.InverseTransformVector(vector2);
								_leftTargetRest = new GunFrame(_leftTargetRest.Position + new System.Numerics.Vector3(vector3.x, vector3.y, vector3.z), _leftTargetRest.Rotation);
								_hold = _hold with
								{
									Left = _leftTargetRest
								};
								Follow();
								Plugin.Logger.ErrorOnce("visual-grip-pulled-into-reach", "the gun model " + _options.Name + " puts the left hand " + Log.Num(num * 100f) + " cm from the shoulder at the hip; the mount pulls it back " + Log.Num(vector2.magnitude * 100f) + " cm along the gun to the arm's " + Log.Num(rules.MaxReach * 100f) + " cm (move the model's right grip back if the hand no longer meets it).");
								return;
							}
						}
						Plugin.Logger.ErrorOnce("visual-grip-out-of-reach", "the gun model " + _options.Name + " puts the " + (pull ? "left" : "right") + " hand " + Log.Num(num * 100f) + " cm from the shoulder at the hip; the arm reaches " + Log.Num(rules.MaxReach * 100f) + " cm. Its " + (pull ? "left" : "right") + " grip point has to come back by " + Log.Num((num - rules.MaxReach) * 100f) + " cm or more (the hand stays where the arm ends).");
					}
				}
			}
		}
		bool Together(LimbIK ik, Transform target, Transform? hand)
		{
			Transform transform2 = ((ik == null) ? null : ik.solver?.bone1?.transform);
			if (transform2 == null)
			{
				return false;
			}
			if (((hand != null) ? UnityEngine.Vector3.Distance(transform2.position, hand.position) : UnityEngine.Vector3.Distance(transform2.position, origin)) <= rules.MaxReach * 1.02f)
			{
				return UnityEngine.Vector3.Distance(target.position, origin) <= 3f;
			}
			return false;
		}
	}

	private void KeepDonorAnimating()
	{
		foreach (Animator componentsInChild in _holder.GetComponentsInChildren<Animator>(includeInactive: true))
		{
			if (!componentsInChild.transform.IsChildOf(_model) && (!(_magazine != null) || !componentsInChild.transform.IsChildOf(_magazine)))
			{
				if (componentsInChild.cullingMode != 0)
				{
					_animators.Add((componentsInChild, componentsInChild.cullingMode));
				}
				componentsInChild.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			}
		}
	}

	private void HideDonor()
	{
		Models.HideRenderers(_holderTransform, (Renderer renderer) => renderer.transform.IsChildOf(_model) || (_magazine != null && renderer.transform.IsChildOf(_magazine)), _hidden);
	}

	private void ShowDonor(List<Exception> failures)
	{
		Attempt(delegate
		{
			Models.ShowRenderers(_hidden);
		}, failures);
		foreach (var animator2 in _animators)
		{
			var (animator, mode) = animator2;
			if (animator != null && !animator.WasCollected)
			{
				Attempt(delegate
				{
					animator.cullingMode = mode;
				}, failures);
			}
		}
		_animators.Clear();
	}

	private void RefreshView()
	{
		int num = (FirstPerson ? 12 : _worldLayer);
		if (_viewLayer != num)
		{
			Models.SetLayer(_model, num);
			_options.Viewed?.Invoke("layer=" + num + " inHand=" + _inHand + " magazine=" + (_magazine != null));
			if (_magazine != null)
			{
				Models.SetLayer(_magazine, num);
			}
			if (_options.ApplyView != null)
			{
				_options.ApplyView(_model, _magazine, num);
			}
			if (_options.ApplyView == null || _sightPart != null)
			{
				ApplySurfaces(num == 12);
			}
			_viewLayer = num;
		}
	}

	private void ApplySurfaces(bool firstPerson)
	{
		if (_surfaces == null)
		{
			_surfaces = ((_options.ApplyView != null) ? HeldSurfaces.Of(_sightPart) : HeldSurfaces.Of(_model, _magazine));
		}
		_surfaces.Show(firstPerson);
	}

	private void Bind()
	{
		Bindings bindings = Capture(_holder, this);
		try
		{
			BindChecked(bindings);
			_native = bindings;
		}
		catch (Exception item)
		{
			List<Exception> list = new List<Exception>();
			if (bindings.WritesAttempted)
			{
				RestoreBindings(_holder, bindings, list);
			}
			if (list.Count == 0)
			{
				throw;
			}
			list.Insert(0, item);
			throw new AggregateException("The gun model binding failed and its rollback was incomplete.", list);
		}
	}

	private void BindChecked(Bindings snapshot)
	{
		GearPartHolder holder = _holder;
		ItemEquippable owner = _owner;
		if (owner != null && (snapshot.Weapon == null || owner.Pointer != snapshot.Weapon.Pointer))
		{
			throw new InvalidOperationException("The weapon changed during the gun model binding.");
		}
		snapshot.WritesAttempted = true;
		snapshot.SyncProxy = _leftProxy;
		holder.m_aRightHand = _rightProxy;
		holder.m_aLeftHand = _leftProxy;
		if (_muzzle != null)
		{
			holder.m_aMuzzle = _muzzle;
		}
		if (_sight != null)
		{
			holder.m_aSightLook = _sight;
		}
		if (_shell != null)
		{
			holder.m_aShellEject = _shell;
		}
		if (_flashlight != null)
		{
			holder.m_aFlashlight = _flashlight;
		}
		if (!(owner == null))
		{
			owner.m_rightHandGripAlign = _rightProxy;
			owner.m_leftHandGripAlign = _leftProxy;
			if (_muzzle != null)
			{
				owner.MuzzleAlign = _muzzle;
			}
			if (_sight != null)
			{
				owner.SightLookAlign = _sight;
			}
			ApplyHold(owner);
			_reachRead = false;
			_hipSince = -1f;
			if (snapshot.SyncIK != null)
			{
				snapshot.SyncIK.SetLeftArmTarget(_leftProxy);
			}
			_options.Bound?.Invoke(owner);
			_boundFirstPerson = FirstPerson;
		}
	}

	public void Release()
	{
		List<Exception> list = new List<Exception>();
		All.Remove(this);
		if (ByHolder.TryGetValue(_holderPointer, out GunMount value) && value == this)
		{
			ByHolder.Remove(_holderPointer);
		}
		_heldItem = IntPtr.Zero;
		_held = null;
		if (_holder != null && !_holder.WasCollected)
		{
			Bindings snapshot = Capture(_holder, this);
			if (snapshot.Weapon != null)
			{
				Attempt(delegate
				{
					_options.Released?.Invoke(snapshot.Weapon.Pointer);
				}, list);
			}
			RestoreBindings(_holder, snapshot, list);
			ShowDonor(list);
		}
		else
		{
			RestoreSyncTarget(_native, list);
		}
		DestroyProxy(_rightProxy, list);
		DestroyProxy(_leftProxy, list);
		if (_magazineObject != null && !_magazineObject.WasCollected)
		{
			Attempt(delegate
			{
				UnityEngine.Object.Destroy(_magazineObject);
			}, list);
		}
		if (_modelObject != null && !_modelObject.WasCollected)
		{
			Attempt(delegate
			{
				_modelObject.SetActive(value: false);
			}, list);
			if (!_options.Adopt)
			{
				Attempt(delegate
				{
					_model.SetParent(null, worldPositionStays: true);
				}, list);
				Attempt(delegate
				{
					UnityEngine.Object.Destroy(_modelObject);
				}, list);
			}
		}
		if (list.Count != 0)
		{
			Plugin.Logger.ErrorOnce("visual-could-not-fully-take-gun-model", "ForgeVisual could not fully take the gun model " + _options.Name + " off: " + list[0]);
		}
	}

	private static void Prune()
	{
		for (int num = All.Count - 1; num >= 0; num--)
		{
			if (!All[num].Alive)
			{
				All[num].Release();
			}
		}
	}

	internal static void TickAll()
	{
		GunPartMount.TickAll();
		if (All.Count == 0)
		{
			return;
		}
		Prune();
		for (int i = 0; i < All.Count; i++)
		{
			GunMount gunMount = All[i];
			if (gunMount._modelObject.activeInHierarchy && !(gunMount._donorGrip == null) && !(gunMount._donorLeft == null) && (!(gunMount._owner != null) || !gunMount._owner.IsFirstPerson))
			{
				gunMount.Follow();
			}
		}
	}

	private static void LookAgain(GearPartHolder? parts)
	{
		try
		{
			Of(parts)?.Refresh();
			GunPartMount.Of(parts)?.Refresh();
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-gun-look-failed", "could not look at a gun model again: " + ex);
		}
	}

	private static void BeforeHolderLateUpdate(FirstPersonItemHolder holder)
	{
		try
		{
			ItemEquippable wieldedItem = holder.WieldedItem;
			if (wieldedItem == null)
			{
				Drop();
				_heldItem = (_inHands = IntPtr.Zero);
				return;
			}
			_inHands = wieldedItem.Pointer;
			GunPartMount.Of(wieldedItem.GearPartHolder)?.Step();
			if (wieldedItem.Pointer != _heldItem)
			{
				Drop();
				_heldItem = wieldedItem.Pointer;
				_held = Find(wieldedItem);
			}
			if (_held == null || !_held.Alive || !_held._modelObject.activeInHierarchy || _held._donorGrip == null || _held._donorLeft == null)
			{
				return;
			}
			if (!_held._inHand || !_held._boundFirstPerson)
			{
				bool num = !_held._inHand;
				_held._inHand = true;
				_held.Refresh();
				if (num)
				{
					_held.Say("in-hand layer=" + _held._viewLayer + " bound=" + _held._boundFirstPerson + " model=" + Local(_held._holderTransform, _held._model) + " rightTarget=" + Local(_held._holderTransform, _held._rightProxy) + " magazineOn=" + (_held._magazineObject != null && _held._magazineObject.activeSelf));
				}
			}
			_held.Follow();
			_held.ReadReach(holder);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-gun-hand-pose-update-failed", "ForgeVisual gun hand pose update failed: " + ex);
		}
	}

	private static GunMount? Find(ItemEquippable item)
	{
		GearPartHolder gearPartHolder = item.GearPartHolder;
		if (gearPartHolder != null && ByHolder.TryGetValue(gearPartHolder.Pointer, out GunMount value))
		{
			value.Say("held via=holder item=" + item.Pointer.ToString("x"));
			return value;
		}
		Transform transform = item.transform;
		foreach (GunMount item2 in All)
		{
			if (item2.Alive)
			{
				bool flag = item2._owner != null && item2._owner.Pointer == item.Pointer;
				if (flag || item2._holderTransform.IsChildOf(transform))
				{
					item2.Say("held via=" + (flag ? "owner" : "child") + " item=" + item.Pointer.ToString("x") + " itemParts=" + ((gearPartHolder != null) ? gearPartHolder.Pointer.ToString("x") : "none") + " mountHolder=" + item2._holderPointer.ToString("x"));
					return item2;
				}
			}
		}
		foreach (GunMount item3 in All)
		{
			if (item3.Alive && item3._missItem != item.Pointer)
			{
				item3._missItem = item.Pointer;
				item3.Say("held-miss item=" + item.Pointer.ToString("x") + " itemParts=" + ((gearPartHolder != null) ? gearPartHolder.Pointer.ToString("x") : "none") + " mountHolder=" + item3._holderPointer.ToString("x") + " mountOwner=" + ((item3._owner != null) ? item3._owner.Pointer.ToString("x") : "none"));
			}
		}
		return null;
	}

	private void Say(string line)
	{
		try
		{
			_options.Viewed?.Invoke(line);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-gun-view-note-failed", "ForgeVisual gun view note failed: " + ex.Message);
		}
	}

	private static string Local(Transform holder, Transform part)
	{
		UnityEngine.Vector3 vector = holder.InverseTransformPoint(part.position);
		return Log.Pos(vector.x, vector.y, vector.z);
	}

	private static void Drop()
	{
		GunMount held = _held;
		_held = null;
		if (held != null && held._inHand)
		{
			held._inHand = false;
			held._boundFirstPerson = false;
			if (held.Alive)
			{
				held.RefreshView();
			}
		}
	}

	private void Follow()
	{
		Transform holderTransform = _holderTransform;
		GunFrame currentParent = Frame(holderTransform, _donorGrip);
		GunFrame currentHand = Frame(holderTransform, _donorLeft);
		Transform model = _model;
		GunFrame frame = GunPose.Follow(in _gripRest, in currentParent, in _modelRest);
		ApplyFrame(holderTransform, model, in frame);
		Transform rightProxy = _rightProxy;
		frame = GunPose.Follow(in _gripRest, in currentParent, in _rightTargetRest);
		ApplyFrame(holderTransform, rightProxy, in frame);
		Transform leftProxy = _leftProxy;
		frame = GunPose.FollowHand(in _gripRest, in currentParent, in _leftRest, in currentHand, in _leftTargetRest);
		ApplyFrame(holderTransform, leftProxy, in frame);
		if (_magazineObject != null && !_magazineObject.WasCollected)
		{
			Transform? magazine = _magazine;
			frame = Carried(in currentParent, _donorMagazine, in _magazineNodeRest, in _magazineRest);
			ApplyFrame(holderTransform, magazine, in frame);
		}
		foreach (var follower in _followers)
		{
			var (transform, node, nodeRest, partRest) = follower;
			if (transform != null)
			{
				frame = Carried(in currentParent, node, in nodeRest, in partRest);
				ApplyFrame(holderTransform, transform, in frame);
			}
		}
	}

	private GunFrame Carried(in GunFrame grip, Transform? node, in GunFrame nodeRest, in GunFrame partRest)
	{
		if (!(node != null))
		{
			return GunPose.Follow(in _gripRest, in grip, in partRest);
		}
		ref GunFrame gripRest = ref _gripRest;
		GunFrame currentHand = Frame(_holderTransform, node);
		return GunPose.FollowHand(in gripRest, in grip, in nodeRest, in currentHand, in partRest);
	}

	private static GunHoldResult Seat(Transform look, Transform native, GunNodes nodes, GunSockets sockets, GunGripEntry? grip, GunMountOptions options, GunHoldRules rules)
	{
		Transform native2 = native;
		Transform look2 = look;
		UnityEngine.Vector3 lossyScale = native2.lossyScale;
		UnityEngine.Vector3 vector = new UnityEngine.Vector3(Models.SafeInverse(lossyScale.x), Models.SafeInverse(lossyScale.y), Models.SafeInverse(lossyScale.z));
		look2.localScale = vector;
		look2.localPosition = UnityEngine.Vector3.zero;
		UnityEngine.Quaternion nativeRotation = UnityEngine.Quaternion.Inverse(native2.rotation);
		Bounds bounds;
		bool flag = Models.NativeBounds(look2, null, out bounds);
		Bounds? drawnBounds = options.DrawnBounds;
		if (drawnBounds.HasValue)
		{
			Bounds valueOrDefault = drawnBounds.GetValueOrDefault();
			if (flag)
			{
				bounds.Encapsulate(valueOrDefault);
			}
			else
			{
				bounds = valueOrDefault;
			}
			flag = true;
		}
		if (!flag)
		{
			throw new InvalidDataException("The gun model " + options.Name + " has no mesh to measure.");
		}
		UnityEngine.Vector3 vector2 = UnityEngine.Quaternion.Inverse(options.Front) * UnityEngine.Vector3.forward;
		UnityEngine.Vector3 size = bounds.size;
		float modelLength = Mathf.Abs(vector2.x) * size.x + Mathf.Abs(vector2.y) * size.y + Mathf.Abs(vector2.z) * size.z;
		System.Numerics.Vector3 nativeRight = Local(nodes.RightHand);
		System.Numerics.Quaternion nativeRightRotation = Turn(nodes.RightHand);
		System.Numerics.Vector3 nativeLeft = Local(nodes.LeftHand);
		System.Numerics.Quaternion nativeLeftRotation = Turn(nodes.LeftHand);
		GunGrip gunGrip = Grip(sockets.RightHand);
		GunGrip modelLeft = ((sockets.LeftHand != null) ? Grip(sockets.LeftHand) : GunHold.LeftGrip(gunGrip, nativeRight, nativeRightRotation, nativeLeft, nativeLeftRotation, rules));
		GunHoldResult result = GunHold.Solve(new GunHoldInput
		{
			NativeRight = nativeRight,
			NativeRightRotation = nativeRightRotation,
			NativeLeft = nativeLeft,
			NativeLeftRotation = nativeLeftRotation,
			NativeMuzzle = ((nodes.Muzzle != null) ? new System.Numerics.Vector3?(Local(nodes.Muzzle)) : null),
			NativeSight = ((nodes.Sight != null) ? new System.Numerics.Vector3?(Local(nodes.Sight)) : null),
			ModelRight = gunGrip,
			ModelLeft = modelLeft,
			ModelMuzzle = ((sockets.Muzzle != null) ? new System.Numerics.Vector3?(Local(sockets.Muzzle)) : null),
			ModelSight = ((sockets.Sight != null) ? new System.Numerics.Vector3?(Local(sockets.Sight)) : null),
			ModelLength = modelLength,
			RightAdjust = (grip?.Right ?? default(GunHandAdjust)),
			LeftAdjust = (grip?.Left ?? default(GunHandAdjust))
		}, rules);
		look2.localScale = vector * result.Scale;
		look2.localPosition = new UnityEngine.Vector3(result.Origin.X, result.Origin.Y, result.Origin.Z);
		if (!GunHold.LengthInRange(result.ShownLength, rules))
		{
			Plugin.Logger.ErrorOnce("visual-gun-size-out-of-range", "the gun model " + options.Name + " is shown " + Log.Num(result.ShownLength * 100f) + " cm long; the game's own guns are " + Log.Num(rules.LengthMin * 100f) + "-" + Log.Num(rules.LengthMax * 100f) + " cm. Build the model at " + Log.Num(rules.LengthMin / rules.ShownScale * 100f) + "-" + Log.Num(rules.LengthMax / rules.ShownScale * 100f) + " cm (it keeps its size).");
		}
		return result;
		GunGrip Grip(Transform? socket)
		{
			if (socket == null)
			{
				return new GunGrip(System.Numerics.Vector3.Zero);
			}
			UnityEngine.Quaternion a = UnityEngine.Quaternion.Inverse(look2.rotation) * socket.rotation;
			return new GunGrip(Local(socket), (UnityEngine.Quaternion.Angle(a, UnityEngine.Quaternion.identity) > 0.5f) ? new System.Numerics.Quaternion?(Turn(socket)) : null);
		}
		System.Numerics.Vector3 Local(Transform node)
		{
			UnityEngine.Vector3 vector3 = native2.InverseTransformPoint(node.position);
			return new System.Numerics.Vector3(vector3.x, vector3.y, vector3.z);
		}
		System.Numerics.Quaternion Turn(Transform node)
		{
			UnityEngine.Quaternion quaternion = nativeRotation * node.rotation;
			return new System.Numerics.Quaternion(quaternion.x, quaternion.y, quaternion.z, quaternion.w);
		}
	}

	internal static PlayerSyncIK? WieldedSyncIK(ItemEquippable? weapon)
	{
		PlayerAgent playerAgent = ((weapon != null) ? weapon.Owner : null);
		PlayerSyncIK playerSyncIK = ((playerAgent != null) ? playerAgent.SyncIK : null);
		if (!(playerAgent != null) || !(playerAgent.Inventory != null) || !(playerAgent.Inventory.WieldedItem == weapon) || !(playerSyncIK != null) || playerSyncIK.m_leftArmSolver == null)
		{
			return null;
		}
		return playerSyncIK;
	}

	private static bool IsProxy(Transform? node, Transform proxy)
	{
		if ((object)node != null)
		{
			return node.Pointer == proxy.Pointer;
		}
		return false;
	}

	private static Bindings Capture(GearPartHolder holder, GunMount? mount)
	{
		ItemEquippable itemEquippable = ForgeCore.Gear.ItemOf(holder);
		Bindings bindings = new Bindings
		{
			Right = holder.m_aRightHand,
			Left = holder.m_aLeftHand,
			Muzzle = holder.m_aMuzzle,
			Sight = holder.m_aSightLook,
			Shell = holder.m_aShellEject,
			Flashlight = holder.m_aFlashlight,
			Weapon = itemEquippable,
			WeaponRight = ((itemEquippable != null) ? itemEquippable.m_rightHandGripAlign : null),
			WeaponLeft = ((itemEquippable != null) ? itemEquippable.m_leftHandGripAlign : null),
			WeaponMuzzle = ((itemEquippable != null) ? itemEquippable.MuzzleAlign : null),
			WeaponSight = ((itemEquippable != null) ? itemEquippable.SightLookAlign : null)
		};
		bindings.SyncIK = WieldedSyncIK(itemEquippable);
		if (bindings.SyncIK != null)
		{
			bindings.SyncLeftTarget = bindings.SyncIK.m_leftArmSolver.target;
		}
		if (mount != null)
		{
			bindings.SyncProxy = mount._leftProxy;
			Bindings native = mount._native;
			if (IsProxy(bindings.Right, mount._rightProxy))
			{
				bindings.Right = mount._donorGrip;
			}
			if (IsProxy(bindings.Left, mount._leftProxy))
			{
				bindings.Left = native.Left;
			}
			if (mount._muzzle != null && bindings.Muzzle == mount._muzzle)
			{
				bindings.Muzzle = native.Muzzle;
			}
			if (mount._sight != null && bindings.Sight == mount._sight)
			{
				bindings.Sight = native.Sight;
			}
			if (mount._shell != null && bindings.Shell == mount._shell)
			{
				bindings.Shell = native.Shell;
			}
			if (mount._flashlight != null && bindings.Flashlight == mount._flashlight)
			{
				bindings.Flashlight = native.Flashlight;
			}
			if (IsProxy(bindings.WeaponRight, mount._rightProxy))
			{
				bindings.WeaponRight = native.WeaponRight;
			}
			if (IsProxy(bindings.WeaponLeft, mount._leftProxy))
			{
				bindings.WeaponLeft = native.WeaponLeft;
			}
			if (mount._muzzle != null && bindings.WeaponMuzzle == mount._muzzle)
			{
				bindings.WeaponMuzzle = native.WeaponMuzzle;
			}
			if (mount._sight != null && bindings.WeaponSight == mount._sight)
			{
				bindings.WeaponSight = native.WeaponSight;
			}
			if (IsProxy(bindings.SyncLeftTarget, mount._leftProxy))
			{
				bindings.SyncLeftTarget = mount._donorLeft;
			}
		}
		return bindings;
	}

	private static void Attempt(Action action, List<Exception> failures)
	{
		try
		{
			action();
		}
		catch (Exception item)
		{
			failures.Add(item);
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

	private static void RestoreSyncTarget(Bindings snapshot, List<Exception> failures)
	{
		Bindings snapshot2 = snapshot;
		if (snapshot2.SyncIK == null || (object)snapshot2.SyncProxy == null)
		{
			return;
		}
		Attempt(delegate
		{
			if (snapshot2.SyncIK.m_leftArmSolver != null && IsProxy(snapshot2.SyncIK.m_leftArmSolver.target, snapshot2.SyncProxy))
			{
				snapshot2.SyncIK.SetLeftArmTarget(Live(snapshot2.SyncLeftTarget));
			}
		}, failures);
	}

	private static void RestoreBindings(GearPartHolder holder, Bindings snapshot, List<Exception> failures)
	{
		GearPartHolder holder2 = holder;
		Bindings snapshot2 = snapshot;
		if (holder2 != null)
		{
			Attempt(delegate
			{
				holder2.m_aRightHand = Live(snapshot2.Right);
			}, failures);
			Attempt(delegate
			{
				holder2.m_aLeftHand = Live(snapshot2.Left);
			}, failures);
			Attempt(delegate
			{
				holder2.m_aMuzzle = Live(snapshot2.Muzzle);
			}, failures);
			Attempt(delegate
			{
				holder2.m_aSightLook = Live(snapshot2.Sight);
			}, failures);
			Attempt(delegate
			{
				holder2.m_aShellEject = Live(snapshot2.Shell);
			}, failures);
			Attempt(delegate
			{
				holder2.m_aFlashlight = Live(snapshot2.Flashlight);
			}, failures);
		}
		ItemEquippable weapon = snapshot2.Weapon;
		if (weapon != null)
		{
			Attempt(delegate
			{
				weapon.m_rightHandGripAlign = Live(snapshot2.WeaponRight);
			}, failures);
			Attempt(delegate
			{
				weapon.m_leftHandGripAlign = Live(snapshot2.WeaponLeft);
			}, failures);
			Attempt(delegate
			{
				weapon.MuzzleAlign = Live(snapshot2.WeaponMuzzle);
			}, failures);
			Attempt(delegate
			{
				weapon.SightLookAlign = Live(snapshot2.WeaponSight);
			}, failures);
			Attempt(delegate
			{
				HeldSettings.Restore(weapon);
			}, failures);
		}
		RestoreSyncTarget(snapshot2, failures);
	}

	internal static GunFrame Frame(Transform holder, Transform part)
	{
		UnityEngine.Vector3 vector = holder.InverseTransformPoint(part.position);
		UnityEngine.Quaternion quaternion = UnityEngine.Quaternion.Inverse(holder.rotation) * part.rotation;
		return new GunFrame(new System.Numerics.Vector3(vector.x, vector.y, vector.z), new System.Numerics.Quaternion(quaternion.x, quaternion.y, quaternion.z, quaternion.w));
	}

	internal static void ApplyFrame(Transform holder, Transform part, in GunFrame frame)
	{
		System.Numerics.Vector3 position = frame.Position;
		System.Numerics.Quaternion rotation = frame.Rotation;
		part.position = holder.TransformPoint(new UnityEngine.Vector3(position.X, position.Y, position.Z));
		part.rotation = holder.rotation * new UnityEngine.Quaternion(rotation.X, rotation.Y, rotation.Z, rotation.W);
	}

	internal static Transform? PlaceSocket(Transform root, Transform? socket, string socketName, System.Numerics.Vector3? point, string name)
	{
		if (point.HasValue)
		{
			System.Numerics.Vector3 valueOrDefault = point.GetValueOrDefault();
			if (socket == null)
			{
				socket = new GameObject(socketName).transform;
				socket.SetParent(root, worldPositionStays: false);
				socket.localRotation = UnityEngine.Quaternion.identity;
			}
			else if (socket.GetComponent<Renderer>() != null)
			{
				throw new InvalidDataException("The grip point of " + name + " names " + socket.name + ", which is a drawn part, not a socket.");
			}
			socket.position = root.TransformPoint(new UnityEngine.Vector3(valueOrDefault.X, valueOrDefault.Y, valueOrDefault.Z));
			return socket;
		}
		return socket;
	}

	private static Transform CreateProxy(Transform holder, string name)
	{
		GameObject gameObject = new GameObject(name);
		try
		{
			gameObject.transform.SetParent(holder, worldPositionStays: false);
			return gameObject.transform;
		}
		catch
		{
			UnityEngine.Object.Destroy(gameObject);
			throw;
		}
	}

	private static void DestroyProxy(Transform? proxy, List<Exception> failures)
	{
		Transform proxy2 = proxy;
		if (!(proxy2 == null) && !proxy2.WasCollected)
		{
			GameObject instance = proxy2.gameObject;
			Attempt(delegate
			{
				instance.SetActive(value: false);
			}, failures);
			Attempt(delegate
			{
				proxy2.SetParent(null, worldPositionStays: true);
			}, failures);
			Attempt(delegate
			{
				UnityEngine.Object.Destroy(instance);
			}, failures);
		}
	}
}
