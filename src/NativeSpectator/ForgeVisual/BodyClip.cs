using System;
using System.Collections.Generic;
using System.Linq;
using Player;
using UnityEngine;

namespace ForgeVisual;

public sealed class BodyClip
{
	private readonly PlayerAgent _agent;

	private readonly BodyClipRig _rig;

	private readonly bool _local;

	private readonly Transform?[] _game;

	private readonly IkPause _ik;

	private static readonly float[] Whole = Enumerable.Repeat(1f, 50).ToArray();

	private readonly OwnBodyOptions _view;

	private OwnBodyView? _own;

	private bool _posing;

	private bool _firstPerson;

	public int Matched { get; }

	public bool Posing => _posing;

	private BodyClip(PlayerAgent agent, BodyClipRig rig, bool local, Transform?[] game, IkPause ik, OwnBodyOptions view)
	{
		_agent = agent;
		_rig = rig;
		_local = local;
		_game = game;
		_ik = ik;
		_view = view;
		Matched = 0;
		for (int i = 0; i < game.Length; i++)
		{
			if (game[i] != null)
			{
				int matched = Matched;
				Matched = matched + 1;
			}
		}
	}

	internal static BodyClip? Bind(PlayerAgent agent, BodyClipRig rig, BodyClipOptions options)
	{
		string text = options.Label ?? ("player " + agent.Owner?.Lookup);
		Animator animatorBody = agent.AnimatorBody;
		Transform transform = ((animatorBody != null) ? animatorBody.GetBoneTransform(HumanBodyBones.Hips) : null);
		if (transform == null)
		{
			Plugin.Logger.ErrorOnce("visual-body-clip-players-body", "ForgeVisual body clip " + text + ": the player's body has no hips; no clip plays on it.");
			return null;
		}
		Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>(StringComparer.Ordinal);
		foreach (Transform componentsInChild in transform.GetComponentsInChildren<Transform>(includeInactive: true))
		{
			dictionary.TryAdd(componentsInChild.name, componentsInChild);
		}
		IReadOnlyList<Transform> bones = rig.Bones;
		Transform[] array = new Transform[bones.Count];
		for (int i = 0; i < bones.Count; i++)
		{
			if (dictionary.TryGetValue(bones[i].name, out var value))
			{
				array[i] = value;
			}
		}
		array[0] = transform;
		bool local = BodyConvert.IsLocal(agent);
		return new BodyClip(agent, rig, local, array, options.PauseIk ? IkPause.Of(agent, null) : IkPause.None, new OwnBodyOptions
		{
			HeadAndArms = false,
			KeepHead = !options.FirstPersonHead,
			Skip = options.FirstPersonSkip
		});
	}

	public bool Pose(AnimationClip clip, float time, Vector3 position, Quaternion rotation)
	{
		if (_agent.WasCollected || _rig.Root == null || _rig.Root.WasCollected)
		{
			return false;
		}
		if (!_posing)
		{
			Pause();
		}
		_rig.Root.SetPositionAndRotation(position, rotation);
		clip.SampleAnimation(_rig.Animated, time);
		IReadOnlyList<Transform> bones = _rig.Bones;
		Transform transform = _game[0];
		if (transform != null && !transform.WasCollected)
		{
			transform.SetPositionAndRotation(bones[0].position, bones[0].rotation);
		}
		for (int i = 1; i < bones.Count; i++)
		{
			Transform transform2 = _game[i];
			if (transform2 != null)
			{
				transform2.localRotation = bones[i].localRotation;
			}
		}
		return true;
	}

	public void Stop()
	{
		FirstPerson(on: false);
		if (_posing)
		{
			_posing = false;
			_ik.Release();
		}
	}

	private void Pause()
	{
		_posing = true;
		_ik.Hold(Whole);
	}

	public void FirstPerson(bool on, Camera? camera = null)
	{
		if (_local && on != _firstPerson)
		{
			_firstPerson = on;
			if (!on)
			{
				_own?.Dispose();
				_own = null;
			}
			else
			{
				_view.Camera = camera;
				_own = new OwnBodyView(_agent, _view);
			}
		}
	}
}
