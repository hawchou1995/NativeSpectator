using System;
using System.Collections.Generic;
using System.IO;
using Enemies;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;

namespace ForgeVisual;

public static class Models
{
	private static readonly NameTable<ModelHandle> All = new NameTable<ModelHandle>();

	public static IReadOnlyList<string> Names => All.Names;

	public static ModelHandle? Get(string name)
	{
		EffectBundle.Ensure(name);
		if (All.TryGet(name, out ModelHandle value))
		{
			return value;
		}
		if (Missing.First("model", name))
		{
			Plugin.Logger.ErrorOnce("visual-has-no-model-model", "ForgeVisual has no model " + name + ": " + Missing.Why(name, Bundles.Known, "model") + ".");
		}
		return null;
	}

	internal static void Index(BundleHandle bundle)
	{
		foreach (ModelHandle allModel in bundle.AllModels)
		{
			string text = All.Add(allModel.Name, allModel);
			if (text != null)
			{
				Plugin.Logger.ErrorOnce("visual-model-not-added", "ForgeVisual model " + allModel.Name + " not added: " + text + ".");
			}
		}
	}

	public static Dressed? Dress(GameObject native, ModelHandle look, DressOptions options)
	{
		if (native == null || native.WasCollected)
		{
			throw new ArgumentNullException("native");
		}
		if (look == null)
		{
			throw new ArgumentNullException("look");
		}
		if (options == null)
		{
			options = DressOptions.Default;
		}
		Transform transform = native.transform;
		Bounds bounds = default(Bounds);
		bool flag = options.FitLength && NativeBounds(transform, null, out bounds);
		GameObject instance = look.Spawn(transform.position, transform.rotation * options.Rotation, transform);
		if (instance == null)
		{
			return null;
		}
		instance.name = options.Name ?? ("ForgeVisual." + look.Name);
		float scale = 1f;
		List<Renderer> hidden = new List<Renderer>();
		if (options.HideNative)
		{
			HideRenderers(transform, (Renderer renderer) => !IsMesh(renderer) || renderer.transform.IsChildOf(instance.transform), hidden);
		}
		if (flag)
		{
			scale = FitTo(instance, transform, bounds, options.MaxScale);
		}
		if (options.Layer)
		{
			SetLayer(instance.transform, native.layer);
		}
		if (OnFirstPersonItem(transform))
		{
			HeldSurfaces.Of(instance.transform).Show(firstPerson: true);
		}
		return new Dressed(native, instance, hidden, scale);
	}

	public static bool OnFirstPersonItem(Transform? t)
	{
		if (t == null)
		{
			return false;
		}
		Il2CppArrayBase<ItemEquippable> componentsInParent = t.GetComponentsInParent<ItemEquippable>(includeInactive: true);
		if (componentsInParent.Length > 0)
		{
			return componentsInParent[0].IsFirstPerson;
		}
		return false;
	}

	public static bool OnGameItem(Transform? t)
	{
		if (t != null)
		{
			return t.GetComponentsInParent<Item>(includeInactive: true).Length > 0;
		}
		return false;
	}

	public static FirstPersonWear? WearFirstPerson(PlayerAgent agent, ModelHandle look, FirstPersonWearOptions options)
	{
		if (agent == null || agent.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		if (look == null)
		{
			throw new ArgumentNullException("look");
		}
		if (options == null)
		{
			throw new ArgumentNullException("options");
		}
		return FirstPersonWear.Build(agent, look, options);
	}

	public static FirstPersonWear? WearFirstPerson(PlayerAgent agent, GameObject model, FirstPersonWearOptions options)
	{
		if (agent == null || agent.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		if (model == null || model.WasCollected)
		{
			throw new ArgumentNullException("model");
		}
		if (options == null)
		{
			throw new ArgumentNullException("options");
		}
		return FirstPersonWear.Build(agent, model, options, options.Label ?? model.name);
	}

	public static PoseTarget? ReadPoseTarget(Transform root, SkinnedMeshRenderer skin, IReadOnlyList<PoseLink> links, string label)
	{
		if (root == null || root.WasCollected)
		{
			throw new ArgumentNullException("root");
		}
		if (skin == null || skin.WasCollected)
		{
			throw new ArgumentNullException("skin");
		}
		return PoseTarget.Read(root, skin, links, label);
	}

	public static PoseTarget? ReadPoseTarget(GameObject instance, ModelHandle model, string label)
	{
		if (instance == null || instance.WasCollected)
		{
			throw new ArgumentNullException("instance");
		}
		if (model == null)
		{
			throw new ArgumentNullException("model");
		}
		IReadOnlyList<PoseLink> bodyLinks = model.BodyLinks;
		if (bodyLinks == null)
		{
			PoseTarget.Error(label, model.Name + " is not declared a body model (ModelHandle.FollowsBodies)");
			return null;
		}
		SkinnedMeshRenderer componentInChildren = instance.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true);
		if (componentInChildren == null)
		{
			PoseTarget.Error(label, "the model has no skinned renderer");
			return null;
		}
		PoseTarget poseTarget = PoseTarget.Read(instance.transform, componentInChildren, bodyLinks, label, model.BodyReach);
		if (poseTarget != null)
		{
			poseTarget.HoldsIn = model.BodyHolds;
		}
		return poseTarget;
	}

	public static PoseCopy? CopyPose(Animator body, PoseTarget target, string label)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		return PoseCopy.Bind(body, target, target.Reach, label);
	}

	public static PoseCopy? CopyPose(Animator body, PoseTarget target, IReadOnlyList<PoseReach> reach, string label)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (reach == null)
		{
			throw new ArgumentNullException("reach");
		}
		return PoseCopy.Bind(body, target, reach, label);
	}

	public static PoseCopy? CopyPose(Transform body, IReadOnlyList<Transform> bones, IReadOnlyList<Matrix4x4> rest, Animator? animator, PoseTarget target, string label)
	{
		if (body == null || body.WasCollected)
		{
			throw new ArgumentNullException("body");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		return PoseCopy.Bind(body, bones, rest, animator, target, label);
	}

	public static HeldMirror MirrorHeld(PlayerAgent agent, int layer, string label)
	{
		if (agent == null || agent.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		return new HeldMirror(agent, null, layer, label);
	}

	public static BodyClipRig? BodyClipRig(Transform root, GameObject animated, string rootBone, string label)
	{
		if (root == null || root.WasCollected)
		{
			throw new ArgumentNullException("root");
		}
		if (animated == null || animated.WasCollected)
		{
			throw new ArgumentNullException("animated");
		}
		return ForgeVisual.BodyClipRig.Create(root, animated, rootBone, label);
	}

	public static BodyClip? BindBodyClip(PlayerAgent agent, BodyClipRig rig, BodyClipOptions options)
	{
		if (agent == null || agent.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		if (rig == null)
		{
			throw new ArgumentNullException("rig");
		}
		return BodyClip.Bind(agent, rig, options ?? new BodyClipOptions());
	}

	public static JointPlayer? BindJoints(PlayerAgent agent)
	{
		PlayerAgent agent2 = agent;
		if (agent2 == null || agent2.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		string refusal;
		JointPlayer jointPlayer = JointPlayer.Bind(agent2.AnimatorBody, (Transform?[] bones) => IkPause.Of(agent2, bones), "player " + agent2.Owner?.Lookup, out refusal);
		if (jointPlayer != null)
		{
			jointPlayer.Reports = true;
		}
		return jointPlayer;
	}

	public static JointPlayer? BindJoints(EnemyAgent enemy, out string? refusal)
	{
		if (enemy == null || enemy.WasCollected)
		{
			throw new ArgumentNullException("enemy");
		}
		JointPlayer jointPlayer = JointPlayer.Bind(enemy.Anim, (Transform?[] _) => IkPause.None, "enemy " + enemy.GlobalID, out refusal);
		if (jointPlayer != null)
		{
			jointPlayer.Reports = true;
		}
		return jointPlayer;
	}

	public static JointPlayer? BindJoints(Animator body, string label, out string? refusal)
	{
		if (body == null || body.WasCollected)
		{
			throw new ArgumentNullException("body");
		}
		return JointPlayer.Bind(body, (Transform?[] _) => IkPause.None, label, out refusal);
	}

	public static JointPlayer? BindArms(Animator arms, string label, out string? refusal)
	{
		if (arms == null || arms.WasCollected)
		{
			throw new ArgumentNullException("arms");
		}
		return JointPlayer.Bind(arms, (Transform?[] _) => IkPause.None, label, out refusal, RigShape.Arms);
	}

	public static FirstPersonArms? BindFirstPersonArms(PlayerAgent agent)
	{
		if (agent == null || agent.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		return FirstPersonArms.Build(agent);
	}

	public static bool FirstPersonArmsReady(PlayerAgent agent)
	{
		if (agent != null && !agent.WasCollected)
		{
			return FirstPersonArms.Ready(agent);
		}
		return false;
	}

	public static OwnBodyView ShowOwnBody(PlayerAgent agent, OwnBodyOptions? options = null)
	{
		if (agent == null || agent.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		if (!agent.IsLocallyOwned)
		{
			throw new ArgumentException("Only the local player's own body can be shown this way.", "agent");
		}
		return new OwnBodyView(agent, options ?? new OwnBodyOptions());
	}

	public static OwnBodyCut? LeaveOutInFirstPerson(SkinnedMeshRenderer renderer, IReadOnlyList<Transform> leftOut)
	{
		if (renderer == null || renderer.WasCollected)
		{
			throw new ArgumentNullException("renderer");
		}
		return OwnBodyCut.Make(renderer, leftOut);
	}

	public static HeldHiding HideHeld(PlayerAgent agent)
	{
		if (agent == null || agent.WasCollected)
		{
			throw new ArgumentNullException("agent");
		}
		List<Renderer> list = new List<Renderer>();
		HeldOff.HoldAll((agent.Inventory == null) ? null : agent.Inventory.WieldedItem, list, meshesOnly: true);
		return new HeldHiding(list);
	}

	public static JointPlayer? BindJoints(Transform root, RigMap map, string label)
	{
		if (root == null || root.WasCollected)
		{
			throw new ArgumentNullException("root");
		}
		if (map == null)
		{
			throw new ArgumentNullException("map");
		}
		return JointPlayer.Bind(root, map, (Transform?[] _) => IkPause.None, label);
	}

	public static bool NativeBounds(Transform root, Transform? skip, out Bounds bounds)
	{
		bounds = default(Bounds);
		int count = 0;
		Matrix4x4 worldToLocalMatrix = root.worldToLocalMatrix;
		foreach (Renderer componentsInChild in root.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (skip != null && componentsInChild.transform.IsChildOf(skip))
			{
				continue;
			}
			if (componentsInChild.TryCast<MeshRenderer>() != null)
			{
				MeshFilter component = componentsInChild.GetComponent<MeshFilter>();
				if (!(component == null) && !(component.sharedMesh == null))
				{
					Encapsulate(ref bounds, ref count, worldToLocalMatrix * componentsInChild.transform.localToWorldMatrix, component.sharedMesh.bounds);
				}
			}
			else if (componentsInChild.TryCast<SkinnedMeshRenderer>() != null)
			{
				Encapsulate(ref bounds, ref count, worldToLocalMatrix, componentsInChild.bounds);
			}
		}
		return count > 0;
	}

	public static bool WorldBounds(IList<Renderer> renderers, out Bounds bounds)
	{
		bounds = default(Bounds);
		bool flag = false;
		for (int i = 0; i < renderers.Count; i++)
		{
			Renderer renderer = renderers[i];
			if (!(renderer == null) && !renderer.WasCollected)
			{
				if (!flag)
				{
					bounds = renderer.bounds;
					flag = true;
				}
				else
				{
					bounds.Encapsulate(renderer.bounds);
				}
			}
		}
		return flag;
	}

	public static Bounds WorldBounds(GameObject instance)
	{
		WorldBounds(instance.GetComponentsInChildren<Renderer>(includeInactive: true), out var bounds);
		return bounds;
	}

	public static Transform? FindSocket(Transform model, string name)
	{
		if (model == null)
		{
			throw new ArgumentNullException("model");
		}
		if (string.IsNullOrEmpty(name))
		{
			throw new ArgumentException("Socket name is required.", "name");
		}
		Transform transform = null;
		for (int i = 0; i < model.childCount; i++)
		{
			Transform child = model.GetChild(i);
			if (!(child.name != name) && !(child.GetComponent<MeshFilter>() != null) && !(child.GetComponent<Renderer>() != null))
			{
				if (transform != null)
				{
					throw new InvalidDataException("Model socket is ambiguous: " + name);
				}
				transform = child;
			}
		}
		return transform;
	}

	public static Transform RequireSocket(Transform model, string name)
	{
		return FindSocket(model, name) ?? throw new InvalidDataException("Model socket missing: " + name);
	}

	public static Transform? Find(Transform root, string name)
	{
		if (root.name == name)
		{
			return root;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform transform = Find(root.GetChild(i), name);
			if ((object)transform != null)
			{
				return transform;
			}
		}
		return null;
	}

	public static void SetLayer(Transform root, int layer)
	{
		root.gameObject.layer = layer;
		for (int i = 0; i < root.childCount; i++)
		{
			SetLayer(root.GetChild(i), layer);
		}
	}

	public static bool IsMesh(Renderer renderer)
	{
		if (!(renderer.TryCast<MeshRenderer>() != null))
		{
			return renderer.TryCast<SkinnedMeshRenderer>() != null;
		}
		return true;
	}

	public static bool Drawn(Renderer renderer)
	{
		if (renderer.enabled)
		{
			return !renderer.forceRenderingOff;
		}
		return false;
	}

	public static int HideRenderers(Transform root, Func<Renderer, bool>? keep, List<Renderer> hidden)
	{
		int num = 0;
		foreach (Renderer componentsInChild in root.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (!(componentsInChild == null) && !HeldOff.IsOff(componentsInChild) && (keep == null || !keep(componentsInChild)))
			{
				HeldOff.SetUnder(componentsInChild, off: true);
				hidden.Add(componentsInChild);
				num++;
			}
		}
		if (num > 0 && Recording.Watched)
		{
			ShownModel model = new ShownModel(ShownModelKind.Hidden, 0, null, root, hidden);
			Recording.Model(in model);
		}
		return num;
	}

	public static Func<Renderer, bool> KeepsSentryEffects(SentryGunInstance sentry)
	{
		SentryGunInstance_Firing_Bullets firing = sentry.m_firingComp?.TryCast<SentryGunInstance_Firing_Bullets>();
		SentryScannerPlane scanner = sentry.m_visualsComp?.TryCast<SentryGunInstance_ScannerVisuals_Plane>()?.m_scannerPlane;
		return delegate(Renderer renderer)
		{
			Transform transform = renderer.transform;
			return (scanner != null && transform.IsChildOf(scanner.transform)) || (firing != null && ((firing.m_muzzleFlash != null && transform.IsChildOf(firing.m_muzzleFlash.transform)) || (firing.MuzzleAlign != null && transform.IsChildOf(firing.MuzzleAlign)) || (firing.ShellEjectAlign != null && transform.IsChildOf(firing.ShellEjectAlign))));
		};
	}

	public static int HideSentryBody(SentryGunInstance sentry, List<Renderer> hidden, Func<Renderer, bool>? alsoKeep = null)
	{
		Func<Renderer, bool> alsoKeep2 = alsoKeep;
		Func<Renderer, bool> effects = KeepsSentryEffects(sentry);
		return HideRenderers(sentry.transform, (Renderer renderer) => !IsMesh(renderer) || effects(renderer) || (alsoKeep2 != null && alsoKeep2(renderer)), hidden);
	}

	public static void ShowRenderers(List<Renderer> hidden)
	{
		if (hidden.Count > 0 && Recording.Watched)
		{
			ShownModel model = new ShownModel(ShownModelKind.Shown, 0, null, null, hidden);
			Recording.Model(in model);
		}
		foreach (Renderer item in hidden)
		{
			if (item != null && !item.WasCollected)
			{
				HeldOff.SetUnder(item, off: false);
			}
		}
		hidden.Clear();
	}

	private static float FitTo(GameObject look, Transform native, Bounds nativeBounds, float maxScale)
	{
		if (nativeBounds.size.z <= 0.0001f)
		{
			return 1f;
		}
		Transform transform = look.transform;
		Vector3 lossyScale = native.lossyScale;
		Vector3 vector = new Vector3(SafeInverse(lossyScale.x), SafeInverse(lossyScale.y), SafeInverse(lossyScale.z));
		if (!NativeBounds(transform, null, out var bounds) || bounds.size.z <= 0.0001f)
		{
			return 1f;
		}
		float num = Mathf.Clamp(Math.Max(nativeBounds.size.z * Math.Abs(lossyScale.z), bounds.size.z) / bounds.size.z, 1f, Math.Max(1f, maxScale));
		transform.localScale = vector * num;
		Vector3 vector2 = native.InverseTransformPoint(transform.TransformPoint(bounds.center));
		float num2 = vector2.z - bounds.size.z * vector.z * num * 0.5f;
		transform.localPosition += new Vector3(nativeBounds.center.x - vector2.x, nativeBounds.center.y - vector2.y, nativeBounds.min.z - num2);
		return num;
	}

	public static void Encapsulate(ref Bounds into, ref int count, Matrix4x4 matrix, Bounds box)
	{
		Vector3 center = box.m_Center;
		Vector3 extents = box.m_Extents;
		float num3;
		float num2;
		float num;
		float num6;
		float num5;
		float num4;
		if (count == 0)
		{
			num3 = (num2 = (num = float.PositiveInfinity));
			num6 = (num5 = (num4 = float.NegativeInfinity));
		}
		else
		{
			Vector3 center2 = into.m_Center;
			Vector3 extents2 = into.m_Extents;
			num3 = center2.x - extents2.x;
			num2 = center2.y - extents2.y;
			num = center2.z - extents2.z;
			num6 = center2.x + extents2.x;
			num5 = center2.y + extents2.y;
			num4 = center2.z + extents2.z;
		}
		for (int i = 0; i < 8; i++)
		{
			float x = center.x + (((i & 1) == 0) ? (0f - extents.x) : extents.x);
			float y = center.y + (((i & 2) == 0) ? (0f - extents.y) : extents.y);
			float z = center.z + (((i & 4) == 0) ? (0f - extents.z) : extents.z);
			Vector3 vector = Vec.Point(matrix, x, y, z);
			num3 = Math.Min(num3, vector.x);
			num2 = Math.Min(num2, vector.y);
			num = Math.Min(num, vector.z);
			num6 = Math.Max(num6, vector.x);
			num5 = Math.Max(num5, vector.y);
			num4 = Math.Max(num4, vector.z);
		}
		into.m_Center = Vec.Of((num3 + num6) * 0.5f, (num2 + num5) * 0.5f, (num + num4) * 0.5f);
		into.m_Extents = Vec.Of((num6 - num3) * 0.5f, (num5 - num2) * 0.5f, (num4 - num) * 0.5f);
		count++;
	}

	internal static float SafeInverse(float v)
	{
		if (!(Math.Abs(v) < 0.0001f))
		{
			return 1f / v;
		}
		return 1f;
	}
}
