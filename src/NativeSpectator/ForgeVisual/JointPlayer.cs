using System;
using System.Collections.Generic;
using System.Numerics;
using ForgeCore;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace ForgeVisual;

public sealed class JointPlayer
{
	private sealed class Track
	{
		internal JointClip? Clip;

		internal float Start;

		internal float Weight;

		internal float Began;

		internal float FadeIn;

		internal float FadeOut;

		internal float Ending;

		internal bool Loop;

		internal bool Fading;

		internal int Generation;

		internal bool Reported;

		internal readonly float[] Mask = new float[50];

		internal float[]? Weights;

		internal bool UsesWeights;
	}

	private static readonly List<JointPlayer> Active = new List<JointPlayer>();

	private static readonly HumanBodyBones[] Humanoid = new HumanBodyBones[50]
	{
		HumanBodyBones.Hips,
		HumanBodyBones.LeftUpperLeg,
		HumanBodyBones.LeftLowerLeg,
		HumanBodyBones.LeftFoot,
		HumanBodyBones.RightUpperLeg,
		HumanBodyBones.RightLowerLeg,
		HumanBodyBones.RightFoot,
		HumanBodyBones.Spine,
		HumanBodyBones.Chest,
		HumanBodyBones.UpperChest,
		HumanBodyBones.LeftShoulder,
		HumanBodyBones.LeftUpperArm,
		HumanBodyBones.LeftLowerArm,
		HumanBodyBones.LeftHand,
		HumanBodyBones.RightShoulder,
		HumanBodyBones.RightUpperArm,
		HumanBodyBones.RightLowerArm,
		HumanBodyBones.RightHand,
		HumanBodyBones.Neck,
		HumanBodyBones.Head,
		HumanBodyBones.LeftThumbProximal,
		HumanBodyBones.LeftThumbIntermediate,
		HumanBodyBones.LeftThumbDistal,
		HumanBodyBones.LeftIndexProximal,
		HumanBodyBones.LeftIndexIntermediate,
		HumanBodyBones.LeftIndexDistal,
		HumanBodyBones.LeftMiddleProximal,
		HumanBodyBones.LeftMiddleIntermediate,
		HumanBodyBones.LeftMiddleDistal,
		HumanBodyBones.LeftRingProximal,
		HumanBodyBones.LeftRingIntermediate,
		HumanBodyBones.LeftRingDistal,
		HumanBodyBones.LeftLittleProximal,
		HumanBodyBones.LeftLittleIntermediate,
		HumanBodyBones.LeftLittleDistal,
		HumanBodyBones.RightThumbProximal,
		HumanBodyBones.RightThumbIntermediate,
		HumanBodyBones.RightThumbDistal,
		HumanBodyBones.RightIndexProximal,
		HumanBodyBones.RightIndexIntermediate,
		HumanBodyBones.RightIndexDistal,
		HumanBodyBones.RightMiddleProximal,
		HumanBodyBones.RightMiddleIntermediate,
		HumanBodyBones.RightMiddleDistal,
		HumanBodyBones.RightRingProximal,
		HumanBodyBones.RightRingIntermediate,
		HumanBodyBones.RightRingDistal,
		HumanBodyBones.RightLittleProximal,
		HumanBodyBones.RightLittleIntermediate,
		HumanBodyBones.RightLittleDistal
	};

	private readonly Transform _root;

	private readonly Transform?[] _bone = new Transform[50];

	private readonly UnityEngine.Quaternion[] _base = new UnityEngine.Quaternion[50];

	private readonly UnityEngine.Vector3 _restHip;

	private readonly float _legHeight;

	private readonly IkPause _ik;

	private readonly System.Numerics.Quaternion[] _turn = new System.Numerics.Quaternion[50];

	private readonly UnityEngine.Quaternion[] _clipWorld = new UnityEngine.Quaternion[50];

	private readonly List<Track> _tracks = new List<Track>();

	private readonly List<int> _activeTracks = new List<int>();

	private readonly float[] _covered = new float[50];

	private readonly UnityEngine.Quaternion[] _heldRotation = new UnityEngine.Quaternion[50];

	private readonly UnityEngine.Vector3[] _heldPosition = new UnityEngine.Vector3[50];

	private readonly bool[] _held = new bool[50];

	private const float HandoffSeconds = 0.15f;

	private readonly UnityEngine.Quaternion[] _from = new UnityEngine.Quaternion[50];

	private readonly float[] _handAt = new float[50];

	private readonly bool[] _hand = new bool[50];

	private int _handing;

	private bool _listed;

	internal const string NoHumanoidBody = "no-humanoid-body";

	internal const string SkeletonMismatch = "skeleton";

	internal bool Reports;

	private const float CaptureRate = 1f / 30f;

	private static readonly Dictionary<(string Avatar, string Controller, string Clip), JointClip> Captured = new Dictionary<(string, string, string), JointClip>();

	public int Matched { get; }

	public bool Playing => _activeTracks.Count > 0;

	public Transform Root => _root;

	public bool Manual { get; set; }

	private bool Busy
	{
		get
		{
			if (!Playing)
			{
				return _handing > 0;
			}
			return true;
		}
	}

	private JointPlayer(Transform root, UnityEngine.Quaternion[] align, Transform?[] bone, UnityEngine.Vector3 restHip, float legHeight, Func<Transform?[], IkPause> ik)
	{
		_root = root;
		_restHip = restHip;
		_legHeight = legHeight;
		for (int i = 0; i < 50; i++)
		{
			_bone[i] = bone[i];
			_base[i] = align[i];
		}
		for (int j = 0; j < bone.Length; j++)
		{
			if (bone[j] != null)
			{
				int matched = Matched;
				Matched = matched + 1;
			}
		}
		_ik = ik(_bone);
	}

	public Transform? Bone(int joint)
	{
		return _bone[joint];
	}

	public System.Numerics.Quaternion Base(int joint)
	{
		return new System.Numerics.Quaternion(_base[joint].x, _base[joint].y, _base[joint].z, _base[joint].w);
	}

	internal static JointPlayer? Bind(Animator animator, Func<Transform?[], IkPause> ik, string label, out string? refusal, RigShape shape = RigShape.Body)
	{
		refusal = "no-humanoid-body";
		if (animator == null || animator.WasCollected)
		{
			Plugin.Logger.ErrorOnce("visual-joint-player-body-has-no-animator", "ForgeVisual joint player " + label + ": the body has no animator; no clip plays on it.");
			return null;
		}
		Transform transform = animator.transform;
		Transform[] array = new Transform[50];
		for (int i = 0; i < 50; i++)
		{
			string name = ((i < 20) ? Humanoid[i].ToString() : (char.ToUpperInvariant(ClipRig.Names[i][0]) + ClipRig.Names[i].Substring(1)));
			array[i] = animator.GetBoneTransform(Humanoid[i]) ?? Models.Find(transform, name);
		}
		return Bind(transform, array, ik, label, shape, out refusal);
	}

	internal static JointPlayer? Bind(Transform root, RigMap map, Func<Transform?[], IkPause> ik, string label)
	{
		Transform[] array = new Transform[50];
		string text = "";
		for (int i = 0; i < 50; i++)
		{
			string text2 = map.PathOf(i);
			if (text2 != null)
			{
				array[i] = root.Find(text2) ?? Models.Find(root, text2);
				if (array[i] == null)
				{
					text = text + ((text.Length > 0) ? ", " : "") + ClipRig.Names[i] + " (" + text2 + ")";
				}
			}
		}
		if (text.Length > 0)
		{
			Plugin.Logger.ErrorOnce("visual-joint-player-map-names-bones-body", "ForgeVisual joint player " + label + ": the map names bones the body does not have: " + text + "; no clip plays on it.");
			return null;
		}
		string refusal;
		return Bind(root, array, ik, label, RigShape.Body, out refusal);
	}

	private static JointPlayer? Bind(Transform root, Transform?[] bone, Func<Transform?[], IkPause> ik, string label, RigShape shape, out string? refusal)
	{
		refusal = "no-humanoid-body";
		int[] array = RigMap.Required(shape);
		string text = "";
		int[] array2 = array;
		foreach (int num in array2)
		{
			if (bone[num] == null)
			{
				text = text + ((text.Length > 0) ? ", " : "") + ClipRig.Names[num];
			}
		}
		if (text.Length > 0)
		{
			Plugin.Logger.ErrorOnce("visual-joint-player-body-lacks-bones", "ForgeVisual joint player " + label + ": the body lacks the bones " + text + "; no clip plays on it.");
			return null;
		}
		Dictionary<IntPtr, UnityEngine.Matrix4x4> dictionary = BodyConvert.BindRest(root, root);
		text = "";
		bool[] array3 = new bool[50];
		System.Numerics.Vector3[] array4 = new System.Numerics.Vector3[50];
		System.Numerics.Quaternion[] array5 = new System.Numerics.Quaternion[50];
		for (int j = 0; j < 50; j++)
		{
			if (bone[j] == null)
			{
				continue;
			}
			if (!dictionary.TryGetValue(bone[j].Pointer, out var value))
			{
				bone[j] = null;
				if (Array.IndexOf(array, j) >= 0)
				{
					text = text + ((text.Length > 0) ? ", " : "") + ClipRig.Names[j];
				}
			}
			else
			{
				array3[j] = true;
				array4[j] = BodyConvert.N(value.GetColumn(3));
				array5[j] = BodyConvert.N(value.rotation);
			}
		}
		if (text.Length > 0)
		{
			Plugin.Logger.ErrorOnce("visual-joint-player-bones-are-no-skinned", "ForgeVisual joint player " + label + ": the bones " + text + " are in no skinned mesh, so their rest pose is unknown; no clip plays on it.");
			return null;
		}
		UnityEngine.Vector3 restHip = BodyConvert.U(array4[0]);
		if (RigMap.FacesBackwards(array3, array4))
		{
			RigMap.TurnAround(array3, array4, array5);
		}
		string text2 = "";
		for (int k = 0; k < 50; k++)
		{
			if (bone[k] == null)
			{
				continue;
			}
			for (int l = k + 1; l < 50; l++)
			{
				if (bone[l] != null && bone[l].Pointer == bone[k].Pointer)
				{
					text2 = text2 + " The joints " + ClipRig.Names[k] + " and " + ClipRig.Names[l] + " are one bone.";
				}
			}
			Transform transform = ((ClipRig.Parent[k] >= 0) ? bone[ClipRig.Parent[k]] : null);
			if (transform != null && !bone[k].IsChildOf(transform))
			{
				text2 = text2 + " " + ClipRig.Names[k] + " is not under " + ClipRig.Names[ClipRig.Parent[k]] + ".";
			}
		}
		text2 += RigMap.Check(array3, array4, shape);
		refusal = "skeleton";
		if (text2.Length > 0)
		{
			Plugin.Logger.ErrorOnce("visual-joint-player-skeleton-does-not-fit", "ForgeVisual joint player " + label + ": the skeleton does not fit the canonical rig:" + text2 + " No clip plays on it.");
			return null;
		}
		RigMap.DropBrokenFingers(array3, bone);
		System.Numerics.Quaternion[] array6 = JointRetarget.Aligned(array3, array4, array5);
		UnityEngine.Quaternion[] array7 = new UnityEngine.Quaternion[50];
		for (int m = 0; m < 50; m++)
		{
			array7[m] = BodyConvert.U(array6[m]);
		}
		float num2 = 0f;
		int num3 = 0;
		array2 = new int[2] { 3, 6 };
		foreach (int num4 in array2)
		{
			if (array3[num4])
			{
				num2 += array4[num4].Y;
				num3++;
			}
		}
		float num5 = ((num3 > 0) ? (restHip.y - num2 / (float)num3) : 0f);
		if (shape == RigShape.Body && !(num5 > 0.1f))
		{
			Plugin.Logger.ErrorOnce("visual-joint-player-bodys-legs-have", "ForgeVisual joint player " + label + ": the body's legs have no height; no clip plays on it.");
			return null;
		}
		refusal = null;
		return new JointPlayer(root, array7, bone, restHip, num5, ik);
	}

	public JointTrack Play(JointClip clip, in JointPlayback playback)
	{
		if (clip == null)
		{
			throw new ArgumentNullException("clip");
		}
		int num = _tracks.FindIndex((Track track) => track.Clip == null);
		if (num < 0)
		{
			num = _tracks.Count;
			_tracks.Add(new Track());
		}
		Track track2 = _tracks[num];
		(playback.Mask ?? JointMask.FullBody).Resolve(track2.Mask, UnderPath);
		bool flag = false;
		for (int i = 0; i < 50; i++)
		{
			if (_bone[i] == null || i >= clip.Joints)
			{
				track2.Mask[i] = 0f;
			}
			flag |= track2.Mask[i] > 0f;
		}
		if (!flag)
		{
			throw new ArgumentException("The mask covers none of this body's bones.", "playback");
		}
		for (int j = 0; j < 50; j++)
		{
			if (!(track2.Mask[j] <= 0f) && !_held[j])
			{
				_heldRotation[j] = _bone[j].localRotation;
				_heldPosition[j] = _bone[j].localPosition;
				_held[j] = true;
				if (_ik.Moves(j))
				{
					BeginHandoff(j, _heldRotation[j]);
				}
			}
		}
		track2.Clip = clip;
		track2.Start = playback.Start;
		track2.Loop = playback.Loop;
		track2.Weight = playback.Weight;
		track2.Began = Time.time;
		track2.FadeIn = playback.FadeIn;
		track2.FadeOut = playback.FadeOut;
		track2.Ending = float.PositiveInfinity;
		track2.Generation++;
		track2.Reported = false;
		track2.Fading = false;
		track2.UsesWeights = false;
		_activeTracks.Add(num);
		Enlist();
		HoldIk();
		ReportStart(num, track2);
		return new JointTrack(this, num, track2.Generation);
	}

	private void ReportStart(int slot, Track track)
	{
		if (Reports && Recording.Watched && track.Clip.Name.Length != 0)
		{
			ShownAnchor anchor = Recording.Anchor(_root);
			if (anchor.Kind != 0)
			{
				track.Reported = true;
				ShownPose pose = new ShownPose(ShownPoseKind.Start, anchor, slot, RecordingNames.Of(track.Clip.Name), Time.time - track.Start, track.Loop, track.Weight, track.FadeIn, track.FadeOut, track.Mask);
				Recording.Pose(in pose);
			}
		}
	}

	private void ReportStop(int slot, float fade)
	{
		Track track = _tracks[slot];
		if (track.Reported && Recording.Watched)
		{
			ShownPose pose = new ShownPose(ShownPoseKind.Stop, Recording.Anchor(_root), slot, 0, 0f, loop: false, 0f, 0f, fade, null);
			Recording.Pose(in pose);
			if (fade <= 0f)
			{
				track.Reported = false;
			}
		}
	}

	public JointTrack CrossFade(in JointTrack from, JointClip clip, in JointPlayback playback, float fade)
	{
		from.Stop(fade);
		return Play(clip, in playback);
	}

	public JointClip? CaptureGameClip(string name, Animator animator, Animator? source, out string? refusal)
	{
		refusal = null;
		if (animator.avatar == null || !animator.avatar.isHuman)
		{
			refusal = "not-human";
			return null;
		}
		RuntimeAnimatorController runtimeAnimatorController = ((source != null) ? source.runtimeAnimatorController : null);
		(string, string, string) key = (animator.avatar.name, (runtimeAnimatorController != null) ? runtimeAnimatorController.name : "", name);
		if (Captured.TryGetValue(key, out JointClip value))
		{
			return value;
		}
		AnimationClip animationClip = FindGameClip(name, runtimeAnimatorController);
		if (animationClip == null)
		{
			refusal = "no-such-clip";
			return null;
		}
		if (!animationClip.humanMotion)
		{
			refusal = "not-human";
			return null;
		}
		JointClip jointClip = Capture(animationClip, animator.gameObject, 1f / 30f);
		jointClip.Name = "game/" + name;
		return Captured[key] = jointClip;
	}

	public static AnimationClip? FindGameClip(string name, RuntimeAnimatorController? controller)
	{
		if (controller != null)
		{
			foreach (AnimationClip animationClip3 in controller.animationClips)
			{
				if (animationClip3.name == name)
				{
					return animationClip3;
				}
			}
		}
		AnimationClip animationClip = null;
		foreach (UnityEngine.Object item in Resources.FindObjectsOfTypeAll(Il2CppType.Of<AnimationClip>()))
		{
			if (!(item.name == name))
			{
				continue;
			}
			AnimationClip animationClip2 = item.TryCast<AnimationClip>();
			if ((object)animationClip2 != null)
			{
				if (animationClip2.humanMotion)
				{
					return animationClip2;
				}
				if ((object)animationClip == null)
				{
					animationClip = animationClip2;
				}
			}
		}
		return animationClip;
	}

	private JointClip Capture(AnimationClip clip, GameObject animated, float rate)
	{
		int num = Math.Max(2, Mathf.CeilToInt(clip.length / rate) + 1);
		int num2 = 20;
		UnityEngine.Quaternion[] array = new UnityEngine.Quaternion[50];
		UnityEngine.Vector3[] array2 = new UnityEngine.Vector3[50];
		for (int i = 0; i < 50; i++)
		{
			Transform transform = _bone[i];
			if ((object)transform != null)
			{
				array[i] = transform.localRotation;
				array2[i] = transform.localPosition;
			}
		}
		UnityEngine.Vector3 localPosition = _root.localPosition;
		UnityEngine.Quaternion localRotation = _root.localRotation;
		System.Numerics.Quaternion[] array3 = new System.Numerics.Quaternion[num * num2];
		System.Numerics.Vector3[] array4 = new System.Numerics.Vector3[num];
		for (int j = 0; j < num; j++)
		{
			clip.SampleAnimation(animated, Math.Min((float)j * rate, clip.length));
			UnityEngine.Quaternion quaternion = UnityEngine.Quaternion.Inverse(_root.rotation);
			for (int k = 0; k < num2; k++)
			{
				Transform transform2 = _bone[k];
				UnityEngine.Quaternion quaternion2 = (((object)transform2 != null) ? (quaternion * transform2.rotation * UnityEngine.Quaternion.Inverse(_base[k])) : ((ClipRig.Parent[k] >= 0) ? new UnityEngine.Quaternion(array3[j * num2 + ClipRig.Parent[k]].X, array3[j * num2 + ClipRig.Parent[k]].Y, array3[j * num2 + ClipRig.Parent[k]].Z, array3[j * num2 + ClipRig.Parent[k]].W) : UnityEngine.Quaternion.identity));
				array3[j * num2 + k] = new System.Numerics.Quaternion(quaternion2.x, quaternion2.y, quaternion2.z, quaternion2.w);
			}
			float y = (_root.InverseTransformPoint(_bone[0].position) - _restHip).y * (ClipRig.LegHeight / _legHeight);
			array4[j] = new System.Numerics.Vector3(0f, y, 0f);
		}
		for (int l = 0; l < 50; l++)
		{
			Transform transform3 = _bone[l];
			if ((object)transform3 != null)
			{
				transform3.localRotation = array[l];
				transform3.localPosition = array2[l];
			}
		}
		_root.localPosition = localPosition;
		_root.localRotation = localRotation;
		return JointClip.FromTurns(rate, num2, array3, array4);
	}

	public void Stop()
	{
		while (_activeTracks.Count > 0)
		{
			List<int> activeTracks = _activeTracks;
			StopSlot(activeTracks[activeTracks.Count - 1]);
		}
	}

	public void Stop(float seconds)
	{
		if (seconds <= 0f)
		{
			Stop();
			return;
		}
		foreach (int activeTrack in _activeTracks)
		{
			FadeSlot(activeTrack, seconds);
		}
	}

	internal void FadeSlot(int slot, float seconds)
	{
		if (seconds <= 0f)
		{
			StopSlot(slot);
			return;
		}
		Track track = _tracks[slot];
		track.FadeOut = seconds;
		track.Fading = true;
		track.Ending = Math.Min(track.Ending, Time.time + seconds);
		ReportStop(slot, seconds);
	}

	internal void SeekSlot(int slot, float elapsed)
	{
		Track track = _tracks[slot];
		track.Start = Time.time - elapsed;
		if (!track.Fading)
		{
			track.Ending = float.PositiveInfinity;
		}
	}

	internal void WeighSlot(int slot, float weight)
	{
		_tracks[slot].Weight = weight;
	}

	internal void WeighJoints(int slot, ReadOnlySpan<float> weights)
	{
		Track track = _tracks[slot];
		Track track2 = track;
		weights.CopyTo(track2.Weights ?? (track2.Weights = new float[50]));
		track.UsesWeights = true;
	}

	internal bool Live(int slot, int generation)
	{
		if (_tracks[slot].Clip != null)
		{
			return _tracks[slot].Generation == generation;
		}
		return false;
	}

	internal float StartOf(int slot)
	{
		return _tracks[slot].Start;
	}

	internal void StopSlot(int slot)
	{
		if (_tracks[slot].Clip == null)
		{
			return;
		}
		ReportStop(slot, 0f);
		_tracks[slot].Clip = null;
		_activeTracks.Remove(slot);
		if (!Playing)
		{
			_ik.Release();
			Array.Clear(_covered);
		}
		else
		{
			HoldIk();
		}
		for (int i = 0; i < 50; i++)
		{
			if (!_held[i] || _covered[i] > 0f)
			{
				continue;
			}
			_held[i] = false;
			Transform transform = _bone[i];
			if (!(transform == null) && !transform.WasCollected)
			{
				if (_ik.Moves(i))
				{
					BeginHandoff(i, transform.localRotation);
					Enlist();
				}
				transform.localRotation = _heldRotation[i];
				transform.localPosition = _heldPosition[i];
			}
		}
	}

	private bool UnderPath(int joint, string path, bool subtree)
	{
		Transform transform = _bone[joint];
		Transform transform2 = _root.Find(path);
		if (transform != null && transform2 != null)
		{
			if (!(transform.Pointer == transform2.Pointer))
			{
				if (subtree)
				{
					return transform.IsChildOf(transform2);
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private void HoldIk()
	{
		Array.Clear(_covered);
		foreach (int activeTrack in _activeTracks)
		{
			for (int i = 0; i < 50; i++)
			{
				_covered[i] = Mathf.Max(_covered[i], _tracks[activeTrack].Mask[i]);
			}
		}
		_ik.Hold(_covered);
	}

	internal static void TickAll()
	{
		float gameTime = Frame.GameTime;
		for (int num = Active.Count - 1; num >= 0; num--)
		{
			JointPlayer jointPlayer = Active[num];
			if (jointPlayer._root == null || jointPlayer._root.WasCollected)
			{
				Active.RemoveAt(num);
				foreach (Track track in jointPlayer._tracks)
				{
					track.Clip = null;
				}
				jointPlayer._activeTracks.Clear();
				jointPlayer._handing = 0;
				jointPlayer._listed = false;
			}
			else if (!jointPlayer.Busy)
			{
				Active.RemoveAt(num);
				jointPlayer._listed = false;
			}
			else if (!jointPlayer.Manual)
			{
				try
				{
					jointPlayer.PoseAll(gameTime);
				}
				catch (Exception error)
				{
					Scene.StepFailed("joint clips", error);
				}
			}
		}
	}

	public void Pose()
	{
		if (Busy && _root != null && !_root.WasCollected)
		{
			PoseAll(Frame.GameTime);
		}
	}

	internal static void StopAll()
	{
		for (int num = Active.Count - 1; num >= 0; num--)
		{
			Active[num].Stop();
		}
	}

	private void PoseAll(float now)
	{
		int num = 0;
		while (num < _activeTracks.Count)
		{
			int num2 = _activeTracks[num];
			Track track = _tracks[num2];
			float time = now - track.Start;
			if (!track.Loop && float.IsPositiveInfinity(track.Ending))
			{
				track.Ending = track.Began + (track.Clip.Duration - (track.Began - track.Start));
			}
			if (now >= track.Ending)
			{
				StopSlot(num2);
				continue;
			}
			float num3 = ((track.FadeIn > 0f) ? Mathf.Clamp01((now - track.Began) / track.FadeIn) : 1f);
			if (track.FadeOut > 0f)
			{
				num3 = Mathf.Min(num3, Mathf.Clamp01((track.Ending - now) / track.FadeOut));
			}
			Pose(track, time, Smooth(num3));
			num++;
		}
		Handoff(now);
	}

	private void Enlist()
	{
		if (!_listed)
		{
			_listed = true;
			Active.Add(this);
		}
	}

	private static float Smooth(float t)
	{
		return t * t * (3f - 2f * t);
	}

	private void BeginHandoff(int j, UnityEngine.Quaternion from)
	{
		_from[j] = from;
		_handAt[j] = Time.time;
		if (!_hand[j])
		{
			_hand[j] = true;
			_handing++;
		}
	}

	private void Handoff(float now)
	{
		if (_handing == 0)
		{
			return;
		}
		for (int i = 0; i < 50; i++)
		{
			if (_hand[i])
			{
				float num = Mathf.Clamp01((now - _handAt[i]) / 0.15f);
				Transform transform = _bone[i];
				if (transform == null || transform.WasCollected || num >= 1f)
				{
					_hand[i] = false;
					_handing--;
				}
				else
				{
					transform.localRotation = UnityEngine.Quaternion.Slerp(_from[i], transform.localRotation, Smooth(num));
				}
			}
		}
	}

	private void Pose(Track track, float time, float envelope)
	{
		track.Clip.Evaluate(time, track.Loop, _turn, out var hip);
		UnityEngine.Quaternion rotation = _root.rotation;
		int joints = track.Clip.Joints;
		for (int i = 0; i < joints; i++)
		{
			System.Numerics.Quaternion quaternion = _turn[i];
			_clipWorld[i] = rotation * new UnityEngine.Quaternion(quaternion.X, quaternion.Y, quaternion.Z, quaternion.W) * _base[i];
		}
		bool flag = track.Mask[0] > 0f;
		for (int j = 0; j < joints; j++)
		{
			float num = track.Mask[j] * track.Weight * envelope * (track.UsesWeights ? track.Weights[j] : 1f);
			Transform transform = _bone[j];
			if (num <= 0f || transform == null || transform.WasCollected)
			{
				continue;
			}
			UnityEngine.Quaternion quaternion2;
			if (flag)
			{
				quaternion2 = _clipWorld[j];
			}
			else
			{
				int num2 = ClipRig.Parent[j];
				while (num2 >= 0 && _bone[num2] == null)
				{
					num2 = ClipRig.Parent[num2];
				}
				if (num2 < 0)
				{
					continue;
				}
				quaternion2 = _bone[num2].rotation * UnityEngine.Quaternion.Inverse(_clipWorld[num2]) * _clipWorld[j];
			}
			transform.rotation = ((num >= 1f) ? quaternion2 : UnityEngine.Quaternion.Slerp(transform.rotation, quaternion2, num));
			if (j == 0)
			{
				float num3 = _legHeight / ClipRig.LegHeight;
				UnityEngine.Vector3 vector = _root.TransformPoint(_restHip + new UnityEngine.Vector3(hip.X, hip.Y, hip.Z) * num3);
				transform.position = ((num >= 1f) ? vector : UnityEngine.Vector3.Lerp(transform.position, vector, num));
			}
		}
	}
}
