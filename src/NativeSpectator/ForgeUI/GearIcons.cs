using System;
using System.Collections.Generic;
using System.IO;
using ForgeCore;
using Gear;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public static class GearIcons
{
	private sealed class Waiting
	{
		internal GearIconRendering.IconRenderJob Job;

		internal uint Category;

		internal GearIconModel Model;

		internal float Since;
	}

	private const float GiveUpSeconds = 20f;

	private static readonly System.Collections.Generic.Dictionary<uint, GearIconModel> Supplied = new System.Collections.Generic.Dictionary<uint, GearIconModel>();

	private static readonly System.Collections.Generic.List<Waiting> Jobs = new System.Collections.Generic.List<Waiting>();

	private static readonly System.Collections.Generic.HashSet<uint> Cleared = new System.Collections.Generic.HashSet<uint>();

	private static readonly System.Collections.Generic.Dictionary<uint, Sprite> Read = new System.Collections.Generic.Dictionary<uint, Sprite>();

	private static readonly System.Collections.Generic.HashSet<uint> Unreadable = new System.Collections.Generic.HashSet<uint>();

	private static readonly System.Collections.Generic.List<GameObject> Decorations = new System.Collections.Generic.List<GameObject>();

	private static IntPtr _hiddenGear;

	internal static bool Building;

	private static ItemEquippable? _built;

	private static IntPtr _builtHolder;

	internal static bool Pending => Jobs.Count != 0;

	public static void Supply(uint category, GearIconModel model)
	{
		if (model == null)
		{
			throw new ArgumentNullException("model");
		}
		if (Supplied.TryGetValue(category, out GearIconModel value))
		{
			if ((Delegate?)value != (Delegate?)model)
			{
				Plugin.Error("ui-gear-icons-category-not-supplied-another", "Gear icons of category " + category + " not supplied: another provider already supplies them.");
			}
		}
		else
		{
			Supplied[category] = model;
		}
	}

	public static void ClearCached(GearIDRange range)
	{
		uint checksum = range.GetChecksum();
		if (Cleared.Add(checksum))
		{
			DeleteFile(checksum);
		}
	}

	public static bool Redraw(GearIDRange range)
	{
		if (GearManager.Current == null)
		{
			return false;
		}
		uint checksum = range.GetChecksum();
		GearManager.m_allGearWithPostedIconJobs?.Remove(checksum);
		GearIconRendering.s_cachedSprites?.Remove(checksum);
		Il2CppReferenceArray<Il2CppSystem.Collections.Generic.Dictionary<uint, RenderTexture>> allGearIconTexturesPerInstanceKey = GearManager.Current.m_allGearIconTexturesPerInstanceKey;
		if (allGearIconTexturesPerInstanceKey != null)
		{
			foreach (Il2CppSystem.Collections.Generic.Dictionary<uint, RenderTexture> item in allGearIconTexturesPerInstanceKey)
			{
				item?.Remove(checksum);
			}
		}
		DeleteFile(checksum);
		GearManager.PostIconJobs(range);
		return true;
	}

	public static bool TryGetDrawn(uint checksum, out Sprite? icon)
	{
		icon = null;
		Il2CppSystem.Collections.Generic.Dictionary<uint, Sprite> s_cachedSprites = GearIconRendering.s_cachedSprites;
		if (s_cachedSprites != null && s_cachedSprites.ContainsKey(checksum))
		{
			Sprite sprite = s_cachedSprites[checksum];
			if (sprite != null)
			{
				icon = sprite;
				return true;
			}
		}
		if (!GearIconRendering.TryGetGearIconFilePath(checksum, out var _))
		{
			return false;
		}
		if (Read.TryGetValue(checksum, out Sprite value) && value != null)
		{
			icon = value;
			return true;
		}
		if (Unreadable.Contains(checksum))
		{
			return false;
		}
		if (!GearIconRendering.TryGetGearIconSprite(checksum, out var icon2) || icon2 == null)
		{
			Unreadable.Add(checksum);
			Plugin.Error("ui-gear-icon-file-unreadable", "The game's icon file of gear " + checksum + " could not be read; that gear is shown without its icon.");
			return false;
		}
		Read[checksum] = icon2;
		icon = icon2;
		return true;
	}

	public static void Unframed(GameObject root)
	{
		if (root == null)
		{
			throw new ArgumentNullException("root");
		}
		Decorations.RemoveAll((GameObject d) => d == null);
		Decorations.Add(root);
	}

	internal static void Frame(GearIconRendering.IconRenderJob job, ref Bounds bounds)
	{
		if (Decorations.Count == 0 || job?.loadedGearGO == null)
		{
			return;
		}
		Decorations.RemoveAll((GameObject d) => d == null);
		Transform transform = job.loadedGearGO.transform;
		System.Collections.Generic.List<Transform> list = new System.Collections.Generic.List<Transform>();
		foreach (GameObject decoration in Decorations)
		{
			if (decoration.transform.IsChildOf(transform))
			{
				list.Add(decoration.transform);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		bool flag = false;
		Bounds bounds2 = default(Bounds);
		foreach (Renderer componentsInChild in job.loadedGearGO.GetComponentsInChildren<Renderer>(includeInactive: false))
		{
			if (componentsInChild == null)
			{
				continue;
			}
			Transform transform2 = componentsInChild.transform;
			bool flag2 = false;
			foreach (Transform item in list)
			{
				if (transform2.IsChildOf(item))
				{
					flag2 = true;
					break;
				}
			}
			if (!flag2)
			{
				if (flag)
				{
					bounds2.Encapsulate(componentsInChild.bounds);
					continue;
				}
				Bounds bounds3 = componentsInChild.bounds;
				flag = true;
				bounds2 = bounds3;
			}
		}
		if (flag)
		{
			bounds = bounds2;
		}
	}

	internal static void Hide(GameObject? gear)
	{
		if (!(gear == null) && !(gear.Pointer == _hiddenGear))
		{
			_hiddenGear = gear.Pointer;
			_built = null;
			_builtHolder = IntPtr.Zero;
			HideNew(gear);
		}
	}

	internal static void FollowBuilds()
	{
		GameHooks.ItemSpawned.After(Spawned);
		Patches.Ensure("Gear.Parts", typeof(GearPartsStartedHook));
	}

	private static void Spawned(ItemSpawn spawn, bool ran)
	{
		if (Building && !(spawn.Item == null))
		{
			Building = false;
			_built = spawn.Item.TryCast<ItemEquippable>();
			_builtHolder = IntPtr.Zero;
			if (_built == null)
			{
				Plugin.Error("ui-gear-icon-build-not-gear", "The item the game spawned for a weapon picture is no gear; it is not followed and its parts stay visible at the world origin while they are built.");
			}
			else
			{
				HideNew(_built.gameObject);
			}
		}
	}

	internal static void PartsStepped(GearPartSpawner spawner)
	{
		IntPtr intPtr = BuiltHolder();
		if (intPtr != IntPtr.Zero)
		{
			GearPartHolder holder = spawner.m_holder;
			if ((object)holder != null && holder.Pointer == intPtr)
			{
				HideNew(_built.gameObject);
			}
		}
	}

	public static bool IsBuilding(GearPartHolder holder)
	{
		if (holder == null)
		{
			return false;
		}
		IntPtr intPtr = BuiltHolder();
		if (intPtr != IntPtr.Zero)
		{
			return holder.Pointer == intPtr;
		}
		return false;
	}

	private static IntPtr BuiltHolder()
	{
		if (_built == null)
		{
			return IntPtr.Zero;
		}
		if (_builtHolder != IntPtr.Zero)
		{
			return _builtHolder;
		}
		GearPartHolder gearPartHolder = _built.GearPartHolder;
		if (gearPartHolder == null)
		{
			Plugin.Error("ui-gear-icon-build-no-holder", "The gun the game builds for a weapon picture has no part holder; its parts are not followed and stay visible at the world origin until the picture is drawn.");
			_built = null;
			return IntPtr.Zero;
		}
		return _builtHolder = gearPartHolder.Pointer;
	}

	private static void HideNew(GameObject gear)
	{
		int num = SpareLayers.Unseen();
		if (num < 0)
		{
			Plugin.Error("ui-gear-icon-no-spare-layer", "No layer is left that no camera draws; the gun the game builds for each weapon picture stays visible at the world origin while it is drawn.");
			return;
		}
		foreach (Transform componentsInChild in gear.GetComponentsInChildren<Transform>(includeInactive: true))
		{
			componentsInChild.gameObject.layer = num;
		}
	}

	private static void DeleteFile(uint checksum)
	{
		Read.Remove(checksum);
		Unreadable.Remove(checksum);
		try
		{
			if (GearIconRendering.TryGetGearIconFilePath(checksum, out var path) && File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-gear-icon-file", "Gear icon file could not be cleared: " + ex);
		}
	}

	internal static bool Load(GearIconRendering.IconRenderJob job)
	{
		GearIDRange gearToRender = job.gearToRender;
		if (gearToRender == null)
		{
			return false;
		}
		uint compID = gearToRender.GetCompID(eGearComponent.Category);
		if (!Supplied.TryGetValue(compID, out GearIconModel value))
		{
			return false;
		}
		IconJobLoad.Begin(job);
		Jobs.Add(new Waiting
		{
			Job = job,
			Category = compID,
			Model = value,
			Since = Time.realtimeSinceStartup
		});
		return true;
	}

	internal static void Update()
	{
		if (Jobs.Count != 0)
		{
			Tick(Time.realtimeSinceStartup);
		}
	}

	internal static void Tick(float now)
	{
		int num = 0;
		while (num < Jobs.Count)
		{
			Waiting waiting = Jobs[num];
			GameObject gameObject = null;
			string failure = null;
			try
			{
				gameObject = waiting.Model(waiting.Job.gearToRender, out failure);
			}
			catch (Exception ex)
			{
				failure = ex.ToString();
			}
			if (gameObject == null && failure == null)
			{
				if (now - waiting.Since < 20f)
				{
					num++;
					continue;
				}
				failure = "the model did not load in " + 20f + " s";
			}
			if (failure != null)
			{
				Plugin.Error("ui-gear-icon-category-empty", "Gear icon of category " + waiting.Category + " is empty: " + failure);
				gameObject = new GameObject("Gear icon (no model)");
			}
			Hide(gameObject);
			IconJobLoad.Complete(waiting.Job, gameObject);
			Jobs.RemoveAt(num);
		}
	}
}
