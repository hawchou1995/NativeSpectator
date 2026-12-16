using System;
using System.Linq;
using AIGraph;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;

namespace ForgeAudio;

internal static class GameContext
{
	internal static bool HasListener;

	internal static bool Reloading;

	internal static bool InLevel;

	internal static Vector3 Ear;

	internal static Vector3 Right;

	internal static Vector3 EarVelocity;

	private static Vector3 _previousEar;

	private static double _previousEarTime;

	private static bool _hadEar;

	internal static int Dimension;

	internal static double Now;

	internal static float Master;

	internal static float Sfx;

	internal static float Music;

	internal static float Dialogue;

	internal static float KitMaster = 1f;

	internal static readonly float[] KitVolume = Enumerable.Repeat(1f, 9).ToArray();

	internal static bool MuteBackground;

	internal static bool Focused;

	internal static bool SlidersRead;

	private static bool _hadLevel;

	private static bool _settingsError;

	private static bool _wasReloading;

	private static bool _levelEnded;

	private static bool _checkpointReloaded;

	private static double _nextSliders;

	private static bool _idleSettled;

	private static readonly Il2CppStructArray<RaycastHit> OcclusionHits = new Il2CppStructArray<RaycastHit>(16L);

	private static Vector3 _followedEar;

	private static int _followedDimension;

	private static readonly Action<PlayerInfo> FollowCheck = delegate(PlayerInfo info)
	{
		if (_followedDimension < 0 && (info.Agent.EyePosition - _followedEar).sqrMagnitude < 4f)
		{
			_followedDimension = (int)info.Agent.DimensionIndex;
		}
	};

	private static double _nextDimension;

	internal static void Subscribe()
	{
		GameEvents.LevelEnded += OnLevelEnded;
		GameEvents.CheckpointReloaded += OnCheckpointReloaded;
	}

	private static void OnLevelEnded()
	{
		_levelEnded = true;
	}

	private static void OnCheckpointReloaded()
	{
		_checkpointReloaded = true;
	}

	private static void ReadSliders()
	{
		try
		{
			CellSettingsData.CellSettings_Audio cellSettings_Audio = CellSettingsManager.SettingsData?.Audio;
			if (cellSettings_Audio?.MasterVolume == null || cellSettings_Audio.SFXVolume == null || cellSettings_Audio.MusicVolume == null || cellSettings_Audio.DialogVolume == null || cellSettings_Audio.MuteInBackground == null)
			{
				throw new InvalidOperationException("Game audio settings are not loaded.");
			}
			Master = cellSettings_Audio.MasterVolume.Value;
			Sfx = cellSettings_Audio.SFXVolume.Value;
			Music = cellSettings_Audio.MusicVolume.Value;
			Dialogue = cellSettings_Audio.DialogVolume.Value;
			MuteBackground = cellSettings_Audio.MuteInBackground.Value;
			if (!float.IsFinite(Master) || !float.IsFinite(Sfx) || !float.IsFinite(Music) || !float.IsFinite(Dialogue))
			{
				throw new InvalidOperationException("Game audio settings are non-finite.");
			}
			_settingsError = false;
			SlidersRead = true;
		}
		catch (Exception ex)
		{
			SlidersRead = false;
			Master = (Sfx = (Music = (Dialogue = 0f)));
			if (!_settingsError)
			{
				AudioLog.Report(AudioError.NotReady, "Game volume unreadable; kit muted: " + ex);
			}
			_settingsError = true;
		}
	}

	internal static void Refresh()
	{
		Now = AudioClock.Now;
		Focused = Application.isFocused;
		if (Now >= _nextSliders)
		{
			_nextSliders = Now + 0.25;
			ReadSliders();
		}
		InLevel = GameEventSources.InLevel;
		Reloading = InLevel && Checkpoint.Recalling;
		bool levelEnded = _levelEnded;
		_levelEnded = false;
		bool checkpointReloaded = _checkpointReloaded;
		_checkpointReloaded = false;
		if (_hadLevel && (!InLevel || levelEnded))
		{
			Engine.Clear(EndReason.LevelExit);
			foreach (AudioLibrary item in Assets.Loaded)
			{
				item.ResetPrewarm();
			}
			BodySounds.Clear();
			WeaponActions.Clear();
		}
		if (checkpointReloaded || (Reloading && !_wasReloading))
		{
			Engine.Clear(EndReason.CheckpointReload);
		}
		bool flag = _hadLevel != InLevel || levelEnded;
		_wasReloading = Reloading;
		_hadLevel = InLevel;
		if (!InLevel && !flag && _idleSettled)
		{
			HasListener = false;
			_hadEar = false;
			EarVelocity = Vector3.zero;
			return;
		}
		_idleSettled = !InLevel;
		PlayerAgent local = Players.Local;
		Camera camera = Players.WorldCamera();
		ListenerOutput.Refresh(camera, Focused, flag);
		HasListener = ListenerOutput.Present && ListenerOutput.Active(camera) && InLevel && !Reloading;
		if (!HasListener)
		{
			_hadEar = false;
			EarVelocity = Vector3.zero;
		}
		if (HasListener)
		{
			Transform transform = camera.transform;
			Ear = transform.position;
			Right = transform.right;
			double num = Now - _previousEarTime;
			EarVelocity = ((_hadEar && num > 0.001 && num < 0.5) ? ((Ear - _previousEar) / (float)num) : Vector3.zero);
			_previousEar = Ear;
			_previousEarTime = Now;
			_hadEar = true;
			ReadDimension(local, camera);
		}
	}

	private static void ReadDimension(PlayerAgent? player, Camera camera)
	{
		bool flag = false;
		if (player != null && !player.WasCollected && player.Alive)
		{
			FPSCamera fPSCamera = player.FPSCamera;
			Camera camera2 = ((fPSCamera == null || fPSCamera.WasCollected) ? null : fPSCamera.m_camera);
			flag = camera2 != null && camera2.Pointer == camera.Pointer;
		}
		if (flag)
		{
			Dimension = (int)player.DimensionIndex;
		}
		else if (Now >= _nextDimension)
		{
			_nextDimension = Now + 0.25;
			Dimension = Followed(Ear) ?? DimensionAt(Ear);
		}
	}

	private static int? Followed(Vector3 ear)
	{
		_followedEar = ear;
		_followedDimension = -1;
		Players.Each(FollowCheck);
		if (_followedDimension >= 0)
		{
			return _followedDimension;
		}
		return null;
	}

	internal static int DimensionAt(Vector3 position, bool preferLocalPlayer = false)
	{
		if (!InLevel)
		{
			return Dimension;
		}
		int num = Dimension;
		if (preferLocalPlayer)
		{
			PlayerAgent local = Players.Local;
			if ((object)local != null && !local.WasCollected)
			{
				num = (int)local.DimensionIndex;
			}
		}
		if (!Level.CourseNodeAt(position, 1f, out AIG_CourseNode _, out int dimension, num))
		{
			return num;
		}
		return dimension;
	}

	internal static float Volume(AudioCategory category)
	{
		return CategoryVolume.Map(category, Master, Sfx, Music, Dialogue, MuteBackground, Focused, KitMaster, KitVolume[(int)category]);
	}

	internal static bool Occluded(Vector3 source, Transform? ownTarget)
	{
		Vector3 vector = source - Ear;
		float magnitude = vector.magnitude;
		if (magnitude <= 0.15f)
		{
			return false;
		}
		int layerMask = (LayerManager.MASK_WORLD | LayerManager.MASK_EXPLOSION_BLOCKERS) & ~(LayerManager.MASK_AGENT | LayerManager.MASK_ENEMY);
		int num = Physics.RaycastNonAlloc(Ear, vector / magnitude, OcclusionHits, magnitude - 0.1f, layerMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			Collider collider = OcclusionHits[i].collider;
			if (!(collider == null) && !collider.WasCollected)
			{
				Transform transform = collider.transform;
				if (!(ownTarget != null) || ownTarget.WasCollected || (!transform.IsChildOf(ownTarget) && !ownTarget.IsChildOf(transform)))
				{
					return true;
				}
			}
		}
		return num == OcclusionHits.Length;
	}
}
