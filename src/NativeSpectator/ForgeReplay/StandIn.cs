using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AK;
using HawReplayAudio;
using HawReplayFoundation;
using HawReplayVisual;
using GameData;
using Gear;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using RootMotion.FinalIK;
using UnityEngine;

namespace ForgeReplay;

internal sealed class StandIn : IDisposable
{
	private struct Layer
	{
		internal int State;

		internal long StartMs;

		internal float Weight;

		internal float Wrong;

		internal bool Told;

		internal bool Retried;

		internal bool GaveUp;
	}

	private readonly GameObject _body;

	private readonly Animator _animator;

	private readonly Action<string, string> _note;

	private static readonly int Forward = UnityEngine.Animator.StringToHash("MoveBackwardForward");

	private static readonly int Right = UnityEngine.Animator.StringToHash("MoveLeftRight");

	private static readonly int Crouch = UnityEngine.Animator.StringToHash("Crouch");

	private static readonly int AimPitch = UnityEngine.Animator.StringToHash("AimDownUp");

	private float _crouchValue;

	private float _forward;

	private float _right;

	private float _aim;

	private const float WalkRate = 7.5f;

	private const float CrouchRate = 6f;

	private Quaternion _yaw = Quaternion.identity;

	private const int Layers = 16;

	private const float WrongSeconds = 0.25f;

	private const float WeightRate = 10f;

	private readonly Layer[] _layers = new Layer[16];

	private bool _moved;

	private readonly HashSet<(int Layer, int State)> _gaveUpOn = new HashSet<(int, int)>();

	private Transform? _socket;

	private readonly Dictionary<int, (GameObject Item, Weapon? Gun, uint Id, Transform? Grip)> _items = new Dictionary<int, (GameObject, Weapon, uint, Transform)>();

	private PlayerSyncIK? _sync;

	private readonly HashSet<IntPtr> _ik = new HashSet<IntPtr>();

	private readonly List<Component> _ikParts = new List<Component>();

	private readonly HashSet<int> _asked = new HashSet<int>();

	private readonly Dictionary<int, string> _lineOf = new Dictionary<int, string>();

	private int _wanted = -1;

	private readonly Quaternion _turn;

	private readonly Transform _place;

	private bool _visible = true;

	private const string RigEffect = "FX_";

	private static int _versions;

	private int _character = -1;

	private string? _outfit;

	private string? _lookLine;

	private PlayerLook? _lookToWear;

	private ILookDress? _dress;

	private long _lookNextMs;

	private const long LookRetryMs = 1000L;

	private static readonly ClothesType[] OutfitTypes = new ClothesType[5]
	{
		ClothesType.Helmet,
		ClothesType.Torso,
		ClothesType.Legs,
		ClothesType.Backpack,
		ClothesType.Palette
	};

	private bool _covered;

	private const string ItemLinePrefix = "item ";

	private const float LampRange = 11f;

	private const float LampAngle = 40f;

	private const float LampIntensity = 0.35f;

	private const float LampForward = 0.2f;

	private static readonly Color LampColour = new Color(1f, 0.963f, 0.731f, 1f);

	private Light? _lamp;

	private Transform? _lampAt;

	private bool _lampOn;

	private Transform? _head;

	private Vector3 _look = Vector3.forward;

	private static readonly uint[] Characters = new uint[4]
	{
		SWITCHES.CHARACTER.SWITCH.CH_01,
		SWITCHES.CHARACTER.SWITCH.CH_02,
		SWITCHES.CHARACTER.SWITCH.CH_03,
		SWITCHES.CHARACTER.SWITCH.CH_04
	};

	private const long RestartMs = 100L;

	private const float AimMetres = 10f;

	private readonly bool _human;

	internal GameObject Body => _body;

	internal Animator Animator => _animator;

	internal bool Held
	{
		get
		{
			if (_body != null)
			{
				return !_body.WasCollected;
			}
			return false;
		}
	}

	internal bool Visible
	{
		get
		{
			return _visible;
		}
		set
		{
			if (value != _visible && Held)
			{
				_visible = value;
				_body.SetActive(value);
				if (value)
				{
					Array.Clear(_layers);
				}
			}
		}
	}

	internal int Version { get; private set; }

	internal Transform? Hand => _socket;

	internal bool Covered
	{
		get
		{
			return _covered;
		}
		set
		{
			if (value == _covered)
			{
				return;
			}
			_covered = value;
			foreach (var (num2, tuple2) in _items)
			{
				if (tuple2.Item1 != null && !tuple2.Item1.WasCollected)
				{
					tuple2.Item1.SetActive(!value && num2 == _wanted);
				}
			}
			Grip();
			Changed();
		}
	}

	internal string HeldName
	{
		get
		{
			if (!_items.TryGetValue(_wanted, out (GameObject, Weapon, uint, Transform) value) || !(value.Item1 != null))
			{
				return "";
			}
			return value.Item1.name;
		}
	}

	internal uint HeldId
	{
		get
		{
			if (!_items.TryGetValue(_wanted, out (GameObject, Weapon, uint, Transform) value))
			{
				return 0u;
			}
			return value.Item3;
		}
	}

	internal int HeldSlot => _wanted;

	private StandIn(GameObject body, Animator animator, Quaternion turn, Action<string, string> note)
	{
		_body = body;
		_place = body.transform;
		_animator = animator;
		_human = animator.isHuman;
		_turn = turn;
		_note = note;
		Changed();
	}

	internal static StandIn? Make(PlayerAgent player, Action<string, string> note, out string why)
	{
		why = "";
		GameObject gameObject = null;
		try
		{
			object obj;
			if (!PlayerAgent.USE_NEW_PLAYER_RIG)
			{
				Il2CppReferenceArray<GameObject> modelsForSync = player.m_modelsForSync;
				obj = ((modelsForSync != null && modelsForSync.Length > 0) ? modelsForSync[0] : null);
			}
			else
			{
				obj = player.m_rigBaseForClothes;
			}
			GameObject gameObject2 = (GameObject)obj;
			if (gameObject2 == null)
			{
				why = "the player has no rig to build a body from";
				return null;
			}
			gameObject = new GameObject("StandInHold");
			gameObject.SetActive(value: false);
			GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject2, gameObject.transform);
			gameObject3.name = "StandIn";
			PlayerSyncModelData componentInChildren = gameObject3.GetComponentInChildren<PlayerSyncModelData>(includeInactive: true);
			Transform transform = ((componentInChildren != null) ? componentInChildren.ItemAlign : null);
			PlayerSyncIK componentInChildren2 = gameObject3.GetComponentInChildren<PlayerSyncIK>(includeInactive: true);
			HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
			List<Component> list = new List<Component>();
			if (componentInChildren2 != null)
			{
				hashSet.Add(componentInChildren2.Pointer);
				Component[] array = new Component[10] { componentInChildren2.m_aimIK, componentInChildren2.m_lookIK, componentInChildren2.m_leftArmIK, componentInChildren2.m_rightArmIK, componentInChildren2.m_bipedIK, componentInChildren2.m_grounderBipedIK, componentInChildren2.m_grounderIK, componentInChildren2.m_fullbodyBipedIK, componentInChildren2.m_FPSSpineIK, componentInChildren2.m_FPSLookAt };
				foreach (Component component in array)
				{
					if (component != null && hashSet.Add(component.Pointer))
					{
						list.Add(component);
					}
				}
			}
			Strip(gameObject3, hashSet);
			Animator componentInChildren3 = gameObject3.GetComponentInChildren<Animator>(includeInactive: true);
			if (componentInChildren3 == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				why = "the rig has no animator";
				return null;
			}
			componentInChildren3.applyRootMotion = false;
			componentInChildren3.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			StandIn standIn = new StandIn(gameObject3, componentInChildren3, gameObject3.transform.localRotation, note)
			{
				_socket = transform
			};
			standIn._head = (standIn._human ? componentInChildren3.GetBoneTransform(HumanBodyBones.Head) : null);
			if (transform == null)
			{
				note("a stand-in has no hand to hold a weapon in", gameObject2.name);
			}
			if (componentInChildren2 != null)
			{
				standIn.KeepIK(componentInChildren2, list);
			}
			gameObject3.transform.SetParent(null, worldPositionStays: false);
			UnityEngine.Object.Destroy(gameObject);
			gameObject3.SetActive(value: true);
			return standIn;
		}
		catch (Exception ex)
		{
			if (gameObject != null && !gameObject.WasCollected)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			why = ex.ToString();
			return null;
		}
	}

	private void KeepIK(PlayerSyncIK sync, List<Component> parts)
	{
		AimIK aimIK = sync.m_aimIK;
		LookAtIK lookIK = sync.m_lookIK;
		LimbIK leftArmIK = sync.m_leftArmIK;
		Transform aimLookOriginTransform = sync.m_aimLookOriginTransform;
		if (aimIK == null || lookIK == null || leftArmIK == null || aimLookOriginTransform == null)
		{
			_note("a stand-in's body lacks some of the game's third-person IK; it stays as animated", ((aimIK == null) ? "aim " : "") + ((lookIK == null) ? "look " : "") + ((leftArmIK == null) ? "left arm " : "") + ((aimLookOriginTransform == null) ? "origin" : ""));
			Off(parts);
			return;
		}
		try
		{
			if (sync.m_FPSSpineIK != null)
			{
				sync.m_FPSSpineIK.enabled = false;
			}
			if (sync.m_FPSLookAt != null)
			{
				sync.m_FPSLookAt.enabled = false;
			}
			Transform transform = aimIK.solver.transform;
			if (transform == null || !transform.IsChildOf(_place))
			{
				aimIK.solver.transform = ((_socket != null) ? _socket : _head);
			}
			sync.Setup(null);
			sync.Enable();
			sync.ZeroAllTargetWeights();
			_sync = sync;
			_ik.Add(sync.Pointer);
			foreach (Component part in parts)
			{
				_ik.Add(part.Pointer);
				_ikParts.Add(part);
			}
		}
		catch (Exception ex)
		{
			_note("a stand-in's third-person IK could not be set up; it stays as animated", ex.Message);
			Off(parts);
		}
	}

	private static void Off(List<Component> parts)
	{
		foreach (Component part in parts)
		{
			Behaviour behaviour = part.TryCast<Behaviour>();
			if ((object)behaviour != null)
			{
				behaviour.enabled = false;
			}
		}
	}

	private static void Strip(GameObject body, HashSet<IntPtr>? keep = null)
	{
		for (int i = 0; i < 2; i++)
		{
			foreach (MonoBehaviour componentsInChild in body.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
			{
				if (componentsInChild != null && (keep == null || !keep.Contains(componentsInChild.Pointer)))
				{
					UnityEngine.Object.DestroyImmediate(componentsInChild);
				}
			}
		}
		foreach (Joint componentsInChild2 in body.GetComponentsInChildren<Joint>(includeInactive: true))
		{
			if (componentsInChild2 != null)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChild2);
			}
		}
		foreach (Rigidbody componentsInChild3 in body.GetComponentsInChildren<Rigidbody>(includeInactive: true))
		{
			if (componentsInChild3 != null)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChild3);
			}
		}
		foreach (Collider componentsInChild4 in body.GetComponentsInChildren<Collider>(includeInactive: true))
		{
			if (componentsInChild4 != null)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChild4);
			}
		}
		foreach (Light componentsInChild5 in body.GetComponentsInChildren<Light>(includeInactive: true))
		{
			if (componentsInChild5 != null)
			{
				componentsInChild5.enabled = false;
			}
		}
	}

	private void Keep()
	{
		foreach (Decay componentsInChild in _body.GetComponentsInChildren<Decay>(includeInactive: true))
		{
			if (componentsInChild != null)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChild);
			}
		}
		Camera main = Camera.main;
		int num = ((main != null) ? main.cullingMask : (-1));
		foreach (Renderer componentsInChild2 in _body.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (componentsInChild2 == null || (_socket != null && componentsInChild2.transform.IsChildOf(_socket)) || PlayerLooks.Worn(componentsInChild2.transform))
			{
				continue;
			}
			if (componentsInChild2.name.StartsWith("FX_", StringComparison.Ordinal))
			{
				componentsInChild2.enabled = false;
				continue;
			}
			if ((num & (1 << componentsInChild2.gameObject.layer)) == 0)
			{
				componentsInChild2.gameObject.layer = 0;
			}
			SkinnedMeshRenderer skinnedMeshRenderer = componentsInChild2.TryCast<SkinnedMeshRenderer>();
			if ((object)skinnedMeshRenderer != null)
			{
				skinnedMeshRenderer.updateWhenOffscreen = true;
			}
		}
		foreach (LODGroup componentsInChild3 in _body.GetComponentsInChildren<LODGroup>(includeInactive: true))
		{
			if (componentsInChild3 != null)
			{
				componentsInChild3.ForceLOD(0);
			}
		}
	}

	private void Changed()
	{
		Version = ++_versions;
	}

	internal void Dress(int character, string outfit, string look)
	{
		if (!Held)
		{
			return;
		}
		if (character != _character || outfit != _outfit)
		{
			TakeOff();
			_character = character;
			_outfit = outfit;
			PutOn(character, outfit);
			_lookNextMs = 0L;
			Changed();
		}
		if (look != _lookLine)
		{
			TakeOff();
			_lookLine = look;
			_lookToWear = Read(look);
			_lookNextMs = 0L;
		}
		if (_dress == null && _lookToWear.HasValue)
		{
			long tickCount = Environment.TickCount64;
			if (tickCount >= _lookNextMs)
			{
				_lookNextMs = tickCount + 1000;
				Wear(_lookToWear.Value);
			}
		}
	}

	private static PlayerLook? Read(string line)
	{
		int num = line.LastIndexOf(' ');
		if (num <= 0)
		{
			return null;
		}
		try
		{
			return new PlayerLook(line.Substring(0, num), Convert.FromBase64String(line.Substring(num + 1)));
		}
		catch (FormatException)
		{
			return null;
		}
	}

	private void Wear(PlayerLook look)
	{
		_dress = PlayerLooks.Dress(look, _animator);
		if (_dress == null)
		{
			return;
		}
		foreach (var value in _items.Values)
		{
			if (value.Item != null && !value.Item.WasCollected)
			{
				DressItem(value.Item.GetComponent<ItemEquippable>());
			}
		}
		Changed();
	}

	private void TakeOff()
	{
		if (_dress != null)
		{
			try
			{
				_dress.Release();
			}
			catch (Exception ex)
			{
				_note("a stand-in's look could not be taken off", ex.Message);
			}
			_dress = null;
			Changed();
		}
	}

	internal string Describe()
	{
		StringBuilder stringBuilder = new StringBuilder("outfit [").Append(_outfit ?? "-").Append("] look ").Append((_dress != null) ? "worn" : (_lookToWear.HasValue ? "waiting" : "none"));
		int num = 0;
		float num2 = 0f;
		string value = "";
		foreach (Renderer componentsInChild in _body.GetComponentsInChildren<Renderer>(includeInactive: false))
		{
			if (!(componentsInChild == null) && componentsInChild.enabled && !componentsInChild.forceRenderingOff)
			{
				num++;
				float magnitude = componentsInChild.bounds.size.magnitude;
				if (magnitude > num2)
				{
					num2 = magnitude;
					value = componentsInChild.name;
				}
			}
		}
		stringBuilder.Append(" meshes ").Append(num).Append(" largest ")
			.Append(value)
			.Append(' ')
			.Append(num2.ToString("0.00", CultureInfo.InvariantCulture))
			.Append(" m");
		if (_items.TryGetValue(_wanted, out (GameObject, Weapon, uint, Transform) value2) && value2.Item1 != null)
		{
			stringBuilder.Append(" weapon ").Append(value2.Item1.transform.position);
			if (value2.Item4 != null)
			{
				stringBuilder.Append(" grip ").Append(value2.Item4.position);
			}
		}
		if (_sync != null)
		{
			Transform transform = _sync.m_aimIK.solver.transform;
			stringBuilder.Append(" aims along ").Append((transform != null) ? transform.name : "-").Append(" ik weights aim ")
				.Append(Two(_sync.m_aimWeight))
				.Append(" look ")
				.Append(Two(_sync.m_lookWeight))
				.Append(" left ")
				.Append(Two(_sync.m_leftArmWeight))
				.Append(" left rotation ")
				.Append(Two(_sync.m_leftArmIK.solver.IKRotationWeight))
				.Append(" solving ")
				.Append(_sync.m_aimIK.enabled);
		}
		else
		{
			stringBuilder.Append(" ik none");
		}
		if (_human)
		{
			Transform boneTransform = _animator.GetBoneTransform(HumanBodyBones.RightHand);
			Transform boneTransform2 = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
			if (boneTransform != null)
			{
				stringBuilder.Append(" right hand ").Append(boneTransform.position);
			}
			if (boneTransform2 != null)
			{
				stringBuilder.Append(" left hand ").Append(boneTransform2.position);
			}
		}
		return stringBuilder.ToString();
	}

	private static string Two(float value)
	{
		return value.ToString("0.00", CultureInfo.InvariantCulture);
	}

	private void PutOn(int character, string outfit)
	{
		try
		{
			DefaultCharacterLayouts.Layout defaultVanityItems = DefaultCharacterLayouts.GetDefaultVanityItems(character & 3);
			Undress();
			RuntimeRigSwitch runtimeRigSwitch = new RuntimeRigSwitch(_body);
			if (defaultVanityItems.Face != null)
			{
				runtimeRigSwitch.Equip(ClothesType.Face, defaultVanityItems.Face);
			}
			string[] array = outfit.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < OutfitTypes.Length; i++)
			{
				uint result;
				uint num = ((i < array.Length && uint.TryParse(array[i], NumberStyles.None, CultureInfo.InvariantCulture, out result)) ? result : 0u);
				if (num == 0 || !GameDataBlockBase<VanityItemsTemplateDataBlock>.HasBlock(num))
				{
					num = defaultVanityItems.GetItemId(OutfitTypes[i]);
				}
				if (num != 0 && GameDataBlockBase<VanityItemsTemplateDataBlock>.HasBlock(num))
				{
					runtimeRigSwitch.Equip(GameDataBlockBase<VanityItemsTemplateDataBlock>.GetBlock(num));
				}
			}
			foreach (MonoBehaviour componentsInChild in _body.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
			{
				if (componentsInChild != null && (_socket == null || !componentsInChild.transform.IsChildOf(_socket)) && !_ik.Contains(componentsInChild.Pointer))
				{
					UnityEngine.Object.DestroyImmediate(componentsInChild);
				}
			}
			Keep();
		}
		catch (Exception ex)
		{
			_note("a stand-in could not put on its outfit", ex.Message);
		}
	}

	private void Undress()
	{
		foreach (Renderer componentsInChild in _body.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (componentsInChild == null)
			{
				continue;
			}
			Transform transform = componentsInChild.transform;
			if ((!(_socket != null) || !transform.IsChildOf(_socket)) && !PlayerLooks.Worn(transform))
			{
				if (_animator.transform.IsChildOf(transform) || (_socket != null && _socket.IsChildOf(transform)) || HoldsIK(transform))
				{
					UnityEngine.Object.DestroyImmediate(componentsInChild);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate(componentsInChild.gameObject);
				}
			}
		}
	}

	private bool HoldsIK(Transform place)
	{
		if (_sync != null && _sync.transform.IsChildOf(place))
		{
			return true;
		}
		foreach (Component ikPart in _ikParts)
		{
			if (ikPart.transform.IsChildOf(place))
			{
				return true;
			}
		}
		return false;
	}

	private void DressItem(ItemEquippable? item)
	{
		if (_dress == null || item == null)
		{
			return;
		}
		try
		{
			_dress.Hold(item);
		}
		catch (Exception ex)
		{
			_note("a stand-in's look could not dress its weapon", ex.Message);
		}
	}

	internal static string ItemLine(uint itemId)
	{
		return "item " + itemId.ToString(CultureInfo.InvariantCulture);
	}

	internal void Hold(int slot, string gearLine)
	{
		string gearLine2 = gearLine;
		if (!Held || _socket == null)
		{
			return;
		}
		if (_lineOf.TryGetValue(slot, out string value) && value != gearLine2)
		{
			if (_items.Remove(slot, out (GameObject, Weapon, uint, Transform) value2) && value2.Item1 != null && !value2.Item1.WasCollected)
			{
				UnityEngine.Object.Destroy(value2.Item1);
			}
			_asked.Remove(slot);
			_lineOf.Remove(slot);
			if (slot == _wanted)
			{
				Grip();
			}
			Changed();
		}
		if (slot != _wanted)
		{
			_wanted = slot;
			foreach (KeyValuePair<int, (GameObject, Weapon, uint, Transform)> item in _items)
			{
				item.Deconstruct(out var key, out var value3);
				int num = key;
				value3.Item1.SetActive(!_covered && num == slot);
			}
			Grip();
			Changed();
		}
		if (_items.ContainsKey(slot) || _asked.Contains(slot) || gearLine2.Length == 0)
		{
			return;
		}
		if (gearLine2.StartsWith("item ", StringComparison.Ordinal))
		{
			_asked.Add(slot);
			_lineOf[slot] = gearLine2;
			SpawnItem(slot, gearLine2);
			return;
		}
		GearIDRange gearIDRange = new GearIDRange(gearLine2);
		GearAssetReading gearAssetReading = HawReplayFoundation.Gear.Prepare(gearIDRange);
		if (gearAssetReading.Status == GearAssetStatus.Loading)
		{
			return;
		}
		_asked.Add(slot);
		_lineOf[slot] = gearLine2;
		if (gearAssetReading.Status == GearAssetStatus.Failed)
		{
			_note("a stand-in could not take its gear", gearAssetReading.Detail);
			return;
		}
		GearManager.AssembleGearAsync(gearIDRange, ItemMode.ThirdPerson, (Action<ItemEquippable>)delegate(ItemEquippable item)
		{
			Made(slot, gearLine2, item);
		});
	}

	private void SpawnItem(int slot, string line)
	{
		uint num = uint.Parse(line.AsSpan("item ".Length), NumberStyles.None, CultureInfo.InvariantCulture);
		if (!ItemSpawnManager.ItemHasMode(num, ItemMode.ThirdPerson))
		{
			_note("an item in a player's hands has no third-person look", "item " + num);
			return;
		}
		ItemDataBlock block = GameDataBlockBase<ItemDataBlock>.GetBlock(num);
		pItemData pItemData = default(pItemData);
		pItemData.itemID_gearCRC = num;
		pItemData.slot = block?.inventorySlot ?? InventorySlot.None;
		pItemData data = pItemData;
		Item item = ItemSpawnManager.SpawnItem(num, ItemMode.ThirdPerson, _socket.position, _socket.rotation, doSetup: true, data, _socket);
		ItemEquippable itemEquippable = ((item != null) ? item.TryCast<ItemEquippable>() : null);
		if (itemEquippable == null)
		{
			if (item != null)
			{
				UnityEngine.Object.Destroy(item.gameObject);
			}
			_note("an item in a player's hands could not be made", "item " + num);
		}
		else
		{
			Made(slot, line, itemEquippable);
		}
	}

	private void Made(int slot, string gearLine, ItemEquippable item)
	{
		try
		{
			if (item == null)
			{
				return;
			}
			if (!Held)
			{
				UnityEngine.Object.Destroy(item.gameObject);
				return;
			}
			if (!_lineOf.TryGetValue(slot, out string value) || value != gearLine)
			{
				UnityEngine.Object.Destroy(item.gameObject);
				return;
			}
			GameObject gameObject = item.gameObject;
			foreach (MonoBehaviour componentsInChild in gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
			{
				if (componentsInChild != null && componentsInChild.TryCast<EX_SpriteMuzzleFlash>() == null)
				{
					componentsInChild.enabled = false;
				}
			}
			item.TryCast<Weapon>()?.m_muzzleFlash?.Stop();
			foreach (Collider componentsInChild2 in gameObject.GetComponentsInChildren<Collider>(includeInactive: true))
			{
				if (componentsInChild2 != null)
				{
					componentsInChild2.enabled = false;
				}
			}
			gameObject.transform.SetParent(_socket, worldPositionStays: false);
			gameObject.transform.localPosition = Vec.Zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
			item.CalcRightHandGripOffset(_socket);
			gameObject.SetActive(!_covered && slot == _wanted);
			_items[slot] = (gameObject, item.TryCast<Weapon>(), item.ItemDataBlock?.persistentID ?? 0, item.LeftHandGripTrans);
			if (slot == _wanted)
			{
				Grip();
			}
			DressItem(item);
			Changed();
		}
		catch (Exception ex)
		{
			_note("a stand-in's weapon could not be put in its hands", ex.Message);
		}
	}

	internal void Lamp(bool on)
	{
		if (!Held)
		{
			return;
		}
		if (_lamp == null)
		{
			if (!on)
			{
				return;
			}
			_head = (_animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Head) : null);
			GameObject gameObject = new GameObject("StandInLamp");
			gameObject.transform.SetParent(_body.transform, worldPositionStays: false);
			_lampAt = gameObject.transform;
			_lamp = gameObject.AddComponent<Light>();
			_lamp.type = LightType.Spot;
			_lamp.range = 11f;
			_lamp.spotAngle = 40f;
			_lamp.intensity = 0.35f;
			_lamp.color = LampColour;
			_lamp.shadows = LightShadows.None;
		}
		_lamp.enabled = (_lampOn = on);
	}

	private void PlaceLamp(Vector3 body)
	{
		float num = Vec.SqrLength(_look);
		if (!(_lampAt == null) && _lampOn && !(num < 1E-06f))
		{
			Vector3 position = ((_head != null) ? _head.position : new Vector3(body.x, body.y + 1.6f, body.z)) + _look * (0.2f / Mathf.Sqrt(num));
			_lampAt.SetPositionAndRotation(position, Quaternion.LookRotation(_look));
		}
	}

	internal void Say(int slot, uint eventId)
	{
		if (Held)
		{
			Vector3 position = ((_head != null) ? _head.position : (_place.position + Vec.Up * 1.6f));
			AudioKit.PostGameEvent(eventId, position, SWITCHES.CHARACTER.GROUP, Characters[slot & 3]);
		}
	}

	internal void Play(int layer, int state, long startMs, long nowMs, float fadeSeconds, float weight, bool jumped, float seconds)
	{
		if (!Held || !_visible || (uint)layer >= 16u)
		{
			return;
		}
		ref Layer reference = ref _layers[layer];
		reference.Weight = ((jumped || !reference.Told) ? weight : Mathf.MoveTowards(reference.Weight, weight, 10f * seconds));
		_animator.SetLayerWeight(layer, reference.Weight);
		float num = Mathf.Max(0f, (float)(nowMs - startMs) / 1000f);
		if (!reference.Told || jumped || reference.State != state || Math.Abs(reference.StartMs - startMs) > 100)
		{
			float fixedTransitionDuration = ((jumped || !reference.Told || num > fadeSeconds) ? 0f : fadeSeconds);
			reference = new Layer
			{
				State = state,
				StartMs = startMs,
				Weight = reference.Weight,
				Told = true
			};
			_animator.CrossFadeInFixedTime(state, fixedTransitionDuration, layer, num);
			_moved = true;
		}
		else
		{
			if (reference.GaveUp || seconds <= 0f)
			{
				return;
			}
			if (_animator.GetCurrentAnimatorStateInfo(layer).shortNameHash == state || (_animator.IsInTransition(layer) && _animator.GetNextAnimatorStateInfo(layer).shortNameHash == state))
			{
				reference.Wrong = 0f;
				return;
			}
			reference.Wrong += seconds;
			if (reference.Wrong < 0.25f)
			{
				return;
			}
			reference.Wrong = 0f;
			if (reference.Retried)
			{
				reference.GaveUp = true;
				if (_gaveUpOn.Add((layer, state)))
				{
					_note("a stand-in's layer does not stay in the state it is told", "layer " + layer + ", state " + state);
				}
			}
			else
			{
				reference.Retried = true;
				_animator.CrossFadeInFixedTime(state, 0f, layer, num);
				_moved = true;
			}
		}
	}

	internal bool MuzzleFlash(out Vector3 muzzle)
	{
		muzzle = ((_body != null) ? _place.position : Vec.Zero);
		if (!_items.TryGetValue(_wanted, out (GameObject, Weapon, uint, Transform) value) || value.Item2 == null || value.Item2.WasCollected || value.Item2.m_muzzleFlash == null)
		{
			return false;
		}
		try
		{
			value.Item2.m_muzzleFlash.Play();
			if (value.Item2.MuzzleAlign != null)
			{
				muzzle = value.Item2.MuzzleAlign.position;
			}
			return true;
		}
		catch (Exception ex)
		{
			_note("a stand-in's muzzle flash could not play", ex.Message);
			return false;
		}
	}

	internal void Pose(Vector3 position, Vector3 look, float forward, float right, float crouch, float aim, float rate, float seconds, bool jumped)
	{
		if (Held && _visible)
		{
			_look = look;
			Vector3 vector = new Vector3(look.x, 0f, look.z);
			if (Vec.SqrLength(vector) > 1E-06f)
			{
				_yaw = Quaternion.LookRotation(vector);
			}
			_place.SetPositionAndRotation(position, _yaw * _turn);
			_forward = (jumped ? forward : Mathf.MoveTowards(_forward, forward, 7.5f * seconds));
			_right = (jumped ? right : Mathf.MoveTowards(_right, right, 7.5f * seconds));
			_crouchValue = (jumped ? crouch : Mathf.MoveTowards(_crouchValue, crouch, 6f * seconds));
			_aim = (jumped ? aim : Mathf.MoveTowards(_aim, aim, 6f * seconds));
			_animator.SetFloat(Forward, _forward);
			_animator.SetFloat(Right, _right);
			_animator.SetFloat(Crouch, _crouchValue);
			_animator.SetFloat(AimPitch, _aim);
			_animator.speed = rate;
			if (rate == 0f && (_moved || jumped))
			{
				_animator.speed = 1f;
				_animator.Update(0f);
				_animator.speed = 0f;
			}
			_moved = false;
			Aim(seconds);
			PlaceLamp(position);
		}
	}

	private void Aim(float seconds)
	{
		float num = Vec.SqrLength(_look);
		if (_sync == null || num < 1E-06f)
		{
			return;
		}
		try
		{
			Vector3 vector = _sync.GetAimLookOrigin() + _look * (10f / Mathf.Sqrt(num));
			_sync.SetAimTarget(vector);
			_sync.SetLookTarget(vector);
			_sync.UpdateIK(seconds);
		}
		catch (Exception ex)
		{
			_note("a stand-in's third-person IK failed; it stays as animated", ex.Message);
			StopIK();
		}
	}

	private void Grip()
	{
		if (_sync == null)
		{
			return;
		}
		try
		{
			if (_covered || !_items.TryGetValue(_wanted, out (GameObject, Weapon, uint, Transform) value) || value.Item1 == null || value.Item1.WasCollected)
			{
				_sync.ZeroAllTargetWeights();
				return;
			}
			_sync.SetAimRef(value.Item1.transform);
			_sync.SetLeftArmTarget(value.Item4);
			_sync.SetAllWeights(1f, 1f, (value.Item4 != null) ? 1f : 0f);
		}
		catch (Exception ex)
		{
			_note("a stand-in's third-person IK failed; it stays as animated", ex.Message);
			StopIK();
		}
	}

	private void StopIK()
	{
		_sync = null;
		foreach (Component ikPart in _ikParts)
		{
			if (ikPart != null && !ikPart.WasCollected)
			{
				Behaviour behaviour = ikPart.TryCast<Behaviour>();
				if ((object)behaviour != null)
				{
					behaviour.enabled = false;
				}
			}
		}
	}

	public void Dispose()
	{
		TakeOff();
		if (Held)
		{
			UnityEngine.Object.Destroy(_body);
		}
	}
}
