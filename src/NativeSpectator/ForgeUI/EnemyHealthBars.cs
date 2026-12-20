using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Enemies;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeUI;

internal static class EnemyHealthBars
{
	private const float SightEvery = 0.1f;

	private const float HeadClearance = 0.3f;

	private const int SightPerFrame = 3;

	private static readonly Dictionary<string, EnemyHealthBar> Registered = new Dictionary<string, EnemyHealthBar>(StringComparer.Ordinal);

	private static readonly ScopeSwitches<EnemyHealthBar> Scopes = new ScopeSwitches<EnemyHealthBar>();

	internal static readonly EnemyBarBook Book = new EnemyBarBook();

	private static readonly Dam_EnemyDamageBase?[] Damage = new Dam_EnemyDamageBase[12];

	private static readonly Transform?[] Body = new Transform[12];

	private static readonly Transform?[]?[] Points = new Transform[12][];

	private static readonly Renderer?[]?[] Skins = new Renderer[12][];

	private static readonly float[] Size = new float[12];

	private static readonly long[] HealthKeys = new long[12];

	private static readonly Vector3[] Anchors = new Vector3[12];

	private static readonly int[] Due = new int[3];

	private static ConfigEntry<bool>? _enabled;

	private static EnemyBarsView? _view;

	private static int _sightCursor;

	private static int _sightMask;

	private static bool _goneHooked;

	internal static bool Used { get; private set; }

	private static EnemyHealthBarStyle? Live
	{
		get
		{
			EnemyHealthBar current = Scopes.Current;
			if (current != null)
			{
				ConfigEntry<bool> enabled = _enabled;
				if (enabled != null && enabled.Value)
				{
					return current.Style;
				}
			}
			return null;
		}
	}

	internal static bool WantsLocalHits
	{
		get
		{
			if (Used)
			{
				return Live != null;
			}
			return false;
		}
	}

	internal static EnemyHealthBar? Add(EnemyHealthBar bars)
	{
		if (Registered.ContainsKey(bars.Id))
		{
			Plugin.Error("ui-enemy-health-bars-not-added-name", bars.Id + ": enemy health bars not added: the name is already taken.");
			return null;
		}
		if (!_goneHooked)
		{
			_goneHooked = true;
			GameHooks.EnemyDead.Before(Gone);
			GameHooks.EnemyDespawned.Before(Gone);
			GameHooks.EnemyDestroyed.Before(Gone);
		}
		LocalHits.Ensure();
		if (_enabled == null)
		{
			_enabled = Settings.Bind("HawChow.NativeSpectator.Core", "EnemyHealthBars", "Enabled", value: true, "Draws the enemy health bars that mods such as Forge Frames switch on: only for enemies you hit and can see. Turn off to hide them in every mod.");
		}
		if (_view == null)
		{
			_view = Hud.Add(ModIds.Join("HawChow.NativeSpectator.Core", "EnemyHealthBars"), new EnemyBarsView(), new HudSlot(HudRegion.World));
			if (_view == null)
			{
				return null;
			}
		}
		Registered.Add(bars.Id, bars);
		Used = true;
		return bars;
	}

	internal static bool IsOn(EnemyHealthBar bars)
	{
		return Scopes.IsOn(bars);
	}

	internal static void SetActive(EnemyHealthBar bars, bool on)
	{
		if ((!on || Registered.ContainsKey(bars.Id)) && Scopes.Set(bars, on) && Scopes.Current == null)
		{
			Clear();
		}
	}

	internal static void Remove(EnemyHealthBar bars)
	{
		SetActive(bars, on: false);
		if (Registered.TryGetValue(bars.Id, out EnemyHealthBar value) && value == bars)
		{
			Registered.Remove(bars.Id);
		}
	}

	internal static void Clear()
	{
		Book.Clear();
		Array.Clear(Damage);
		Array.Clear(Body);
		Array.Clear(Points);
		Array.Clear(Skins);
	}

	internal static void LocalHit(Dam_EnemyDamageBase target, float before, float after, float max)
	{
		EnemyHealthBarStyle live = Live;
		if (live != null)
		{
			long key = (long)target.Pointer;
			long evictedKey;
			int num = Book.Hit(key, Frame.GameTime, before, after, max, live.MaxBars, out evictedKey);
			if (Damage[num] == null || Damage[num].Pointer != target.Pointer)
			{
				Attach(num, target);
			}
			if (after <= 0f)
			{
				Book.Remove(key);
				Detach(num);
			}
		}
	}

	private static void Attach(int slot, Dam_EnemyDamageBase target)
	{
		Damage[slot] = target;
		HealthKeys[slot] = Combat.EnemyKey(target);
		Points[slot] = null;
		Skins[slot] = null;
		EnemyAgent owner = target.Owner;
		Transform transform = ((owner == null) ? null : owner.transform);
		Body[slot] = transform;
		Size[slot] = ((owner == null) ? 1f : Math.Max(0.5f, owner.SizeMultiplier));
		if (transform == null)
		{
			return;
		}
		Il2CppReferenceArray<Dam_EnemyDamageLimb> damageLimbs = target.DamageLimbs;
		if (damageLimbs != null)
		{
			int num = 0;
			for (int i = 0; i < damageLimbs.Length; i++)
			{
				if (damageLimbs[i] != null && damageLimbs[i].transform != null)
				{
					num++;
				}
			}
			if (num > 0)
			{
				Transform[] array = new Transform[num];
				num = 0;
				for (int j = 0; j < damageLimbs.Length; j++)
				{
					if (damageLimbs[j] != null)
					{
						Transform transform2 = damageLimbs[j].transform;
						if ((object)transform2 != null)
						{
							array[num++] = transform2;
						}
					}
				}
				Points[slot] = array;
				return;
			}
		}
		Il2CppArrayBase<SkinnedMeshRenderer> componentsInChildren = owner.GetComponentsInChildren<SkinnedMeshRenderer>();
		if (componentsInChildren != null && componentsInChildren.Length > 0)
		{
			Renderer[] array2 = new Renderer[componentsInChildren.Length];
			for (int k = 0; k < array2.Length; k++)
			{
				array2[k] = componentsInChildren[k];
			}
			Skins[slot] = array2;
		}
	}

	private static void Detach(int slot)
	{
		Damage[slot] = null;
		Body[slot] = null;
		Points[slot] = null;
		Skins[slot] = null;
	}

	internal static void Gone(EnemyAgent agent)
	{
		if (!Used || agent == null)
		{
			return;
		}
		for (int i = 0; i < 12; i++)
		{
			Dam_EnemyDamageBase dam_EnemyDamageBase = Damage[i];
			if (!(dam_EnemyDamageBase == null) && Book.Bars[i].Used)
			{
				EnemyAgent enemyAgent = (NativeObjects.Gone(dam_EnemyDamageBase) ? null : dam_EnemyDamageBase.Owner);
				if (!(enemyAgent != null) || !(enemyAgent.Pointer != agent.Pointer))
				{
					Book.Remove(Book.Bars[i].Key);
					Detach(i);
				}
			}
		}
	}

	internal static bool Prepare(float now, float dt, out EnemyHealthBarStyle? style, out ClipTransform clip, out Vector3 eye)
	{
		clip = default(ClipTransform);
		eye = default(Vector3);
		style = Live;
		if (style == null)
		{
			return false;
		}
		if (!WorldView.Read(out clip, out eye))
		{
			return false;
		}
		if (_sightMask == 0)
		{
			_sightMask = LayerManager.MASK_WORLD;
		}
		for (int i = 0; i < 12; i++)
		{
			ref EnemyBarBook.Bar reference = ref Book.Bars[i];
			Dam_EnemyDamageBase dam_EnemyDamageBase = Damage[i];
			if (!reference.Used)
			{
				if (dam_EnemyDamageBase != null)
				{
					Detach(i);
				}
				continue;
			}
			if (NativeObjects.Gone(dam_EnemyDamageBase) || NativeObjects.Gone(Body[i]))
			{
				Book.Remove(reference.Key);
				Detach(i);
				continue;
			}
			float num = Combat.EnemyHealth(HealthKeys[i], dam_EnemyDamageBase);
			if (num <= 0f)
			{
				Book.Remove(reference.Key);
				Detach(i);
			}
			else
			{
				float healthMax_k__BackingField = dam_EnemyDamageBase._HealthMax_k__BackingField;
				Book.Sync(i, (healthMax_k__BackingField > 0f) ? (num / healthMax_k__BackingField) : 0f);
				Anchors[i] = ComputeAnchor(i);
			}
		}
		Book.Tick(now, dt, style.Linger);
		int num2 = Book.DueSight(now, Due, 3, ref _sightCursor, 0.1f);
		for (int j = 0; j < num2; j++)
		{
			int num3 = Due[j];
			Book.Bars[num3].InSight = !EngineCalls.Blocked(eye, Anchor(num3), _sightMask);
		}
		return true;
	}

	internal static Vector3 Anchor(int slot)
	{
		return Anchors[slot];
	}

	private static Vector3 ComputeAnchor(int slot)
	{
		Vector3 result = EngineCalls.Position(Body[slot]);
		float num = Size[slot];
		Transform[] array = Points[slot];
		if (array != null)
		{
			float num2 = float.NegativeInfinity;
			foreach (Transform transform in array)
			{
				if (!NativeObjects.Gone(transform))
				{
					Vector3 vector = EngineCalls.Position(transform);
					if (!(vector.y <= num2))
					{
						num2 = vector.y;
						result.x = vector.x;
						result.z = vector.z;
					}
				}
			}
			if (num2 > float.NegativeInfinity)
			{
				result.y = num2 + 0.3f * num;
				return result;
			}
		}
		Renderer[] array2 = Skins[slot];
		if (array2 != null)
		{
			float num3 = float.NegativeInfinity;
			foreach (Renderer renderer in array2)
			{
				if (!NativeObjects.Gone(renderer) && EngineCalls.Bounds(renderer, out var center, out var extents))
				{
					float num4 = center.y + extents.y;
					if (num4 > num3)
					{
						num3 = num4;
					}
				}
			}
			if (num3 > float.NegativeInfinity)
			{
				result.y = num3 + 0.15f * num;
				return result;
			}
		}
		result.y += 1.8f * num;
		return result;
	}

	internal static bool Tracked(int slot)
	{
		return Body[slot] != null;
	}
}
