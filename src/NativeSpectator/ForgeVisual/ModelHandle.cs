using System;
using System.Collections.Generic;
using System.IO;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class ModelHandle
{
	private readonly string _asset;

	private GameObject? _prefab;

	private bool _dressed;

	private bool _failed;

	internal readonly int Seen;

	public BundleHandle Bundle { get; }

	public string Name { get; }

	public GameObject Prefab
	{
		get
		{
			GameObject gameObject = _prefab;
			if ((object)gameObject == null)
			{
				GameObject? obj = Assets.Get<GameObject>(Bundle.ModId, Bundle.Bundle, _asset) ?? throw new InvalidDataException("ForgeVisual model " + Name + " has no prefab in its bundle.");
				GameObject gameObject2 = obj;
				_prefab = obj;
				gameObject = gameObject2;
			}
			return gameObject;
		}
	}

	public bool Ready
	{
		get
		{
			if (_dressed)
			{
				return true;
			}
			if (_failed || !Bundle.Prepare())
			{
				return false;
			}
			try
			{
				Bundle.Dress(_asset, Prefab);
				return _dressed = true;
			}
			catch (Exception ex)
			{
				_failed = true;
				Log.For(Bundle.ModId).ErrorOnce("visual-model-could-not-prepare-materials", "ForgeVisual model " + Name + " could not be prepared; it is not shown: " + ex);
				return false;
			}
		}
	}

	internal int BodyHolds { get; private set; } = -1;

	internal IReadOnlyList<PoseLink>? BodyLinks { get; private set; }

	internal IReadOnlyList<PoseReach> BodyReach { get; private set; } = Array.Empty<PoseReach>();

	internal ModelHandle(BundleHandle bundle, string name, string asset)
	{
		Bundle = bundle;
		Name = name;
		_asset = asset;
		Seen = RecordingNames.Of(name);
	}

	public bool HasNode(Func<string, bool> path)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		if (Bundle.Lists(_asset, path))
		{
			return true;
		}
		Transform transform = Prefab.transform;
		foreach (Transform componentsInChild in transform.GetComponentsInChildren<Transform>(includeInactive: true))
		{
			if (!(componentsInChild.Pointer == transform.Pointer))
			{
				string text = componentsInChild.name;
				Transform parent = componentsInChild.parent;
				while (parent != null && parent.Pointer != transform.Pointer)
				{
					text = parent.name + "/" + text;
					parent = parent.parent;
				}
				if (path(text))
				{
					return true;
				}
			}
		}
		return false;
	}

	public GameObject? Spawn(Vector3 position, Quaternion rotation, Transform? parent = null)
	{
		GameObject gameObject = Make(position, rotation, parent);
		if (gameObject != null && Recording.Watched && !Models.OnGameItem(parent))
		{
			ShownModel model = new ShownModel(ShownModelKind.Spawned, Seen, gameObject, parent, null);
			Recording.Model(in model);
		}
		return gameObject;
	}

	internal GameObject? Make(Vector3 position, Quaternion rotation, Transform? parent = null)
	{
		if (!Ready)
		{
			return null;
		}
		if (!(parent == null))
		{
			return UnityEngine.Object.Instantiate(Prefab, position, rotation, parent);
		}
		return UnityEngine.Object.Instantiate(Prefab, position, rotation);
	}

	public void FollowsBodies(IReadOnlyList<PoseLink> links, IReadOnlyList<PoseReach> reach, int holdsIn = -1)
	{
		if (links == null || reach == null)
		{
			throw new ArgumentNullException((links == null) ? "links" : "reach");
		}
		string text = PoseSolver.Validate(links);
		if (text != null)
		{
			throw new ArgumentException("The pose links of " + Name + " are wrong: " + text, "links");
		}
		string text2 = PoseSolver.ValidateReach(reach, links.Count);
		if (text2 != null)
		{
			throw new ArgumentException("The reach of " + Name + " is wrong: " + text2, "reach");
		}
		if (holdsIn < -1 || holdsIn >= links.Count)
		{
			throw new ArgumentException("The holding link of " + Name + " is not one of its " + links.Count + " links", "holdsIn");
		}
		BodyLinks = links;
		BodyReach = reach;
		BodyHolds = holdsIn;
	}
}
