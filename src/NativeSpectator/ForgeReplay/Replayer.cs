using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ChainedPuzzles;
using Enemies;
using ForgeAudio;
using ForgeCore;
#if FORGECORE_EXTERNAL
using ChunkLog = ForgeReplay.CompatChunks.ChunkLog;
#endif
using ForgeUI;
using GameData;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeReplay;

internal static class Replayer
{
	private sealed class HiddenRenderers
	{
		private readonly System.Collections.Generic.List<Renderer> _list = new System.Collections.Generic.List<Renderer>();

		private readonly System.Collections.Generic.HashSet<IntPtr> _pointers = new System.Collections.Generic.HashSet<IntPtr>();

		internal void Hide(Il2CppArrayBase<Renderer> renderers)
		{
			foreach (Renderer renderer in renderers)
			{
				if (renderer != null && renderer.enabled)
				{
					Hide(renderer);
				}
			}
		}

		internal void Hide(Renderer renderer)
		{
			renderer.enabled = false;
			if (_pointers.Add(renderer.Pointer))
			{
				_list.Add(renderer);
			}
		}

		internal void Restore()
		{
			foreach (Renderer item in _list)
			{
				if (item != null)
				{
					item.enabled = true;
				}
			}
			_list.Clear();
			_pointers.Clear();
		}
	}

	private static Stream? _stream;

	private static Timeline? _timeline;

	private static PlaybackClock? _clock;

	private static Analysis? _analysis;

	private static int _follow;

	private static bool _active;

	private static bool _lateRegistered;

	private static bool _relayPlayback;

	private static float _nextRelayRead;

	private static uint? _queuedTimelineJump;

	private const uint LiveBufferMs = 2500u;

	private static readonly WorldStateSetter Setter = new WorldStateSetter();

	private static ReplayEntry? _pending;

	private static Task<Analysis>? _analysing;

	private static CancellationTokenSource? _cancelAnalysis;

	private const uint MaxRideMs = 30000u;

	private const float MaxElevatorSeconds = 60f;

	private const float MaxPrepareSeconds = 30f;

	private static bool _preparing;

	private static bool _leftElevator;

	private static float _prepareFrom;

	private static uint _startMs;

	private static readonly System.Collections.Generic.Dictionary<ulong, (bool Notable, bool Boss, bool Big)> NotableEnemies = new System.Collections.Generic.Dictionary<ulong, (bool, bool, bool)>();

	private static System.Collections.Generic.HashSet<uint>? _scouts;

	private static ExitScanSettleGate? _exitScan;

	private static readonly System.Collections.Generic.HashSet<IntPtr> ExitPuzzles = new System.Collections.Generic.HashSet<IntPtr>();

	private static bool _frozen;

	private static float _scaleBefore = 1f;

	private static bool _clearEffects;

	private static float _jumpedAt;

	private const float SettleSeconds = 0.15f;

	private static readonly HiddenRenderers HiddenBody = new HiddenRenderers();

	private static readonly HiddenRenderers HiddenHeld = new HiddenRenderers();

	private static float _nextSweep;

	private static float _nextBody;

	private static float _nextHeld;

	private static float _nextWield;

	private static float _heldHotUntil;

	private static int _wielded = -2;

	internal static ReplayEntry? Pending
	{
		get
		{
			return _pending;
		}
		private set
		{
			_pending = value;
			Puppets.Playback = value != null;
		}
	}

	internal static bool Active => _active;

	internal static PlaybackClock? Clock => _clock;

	internal static Timeline? Track => _timeline;

	internal static Analysis? Report => _analysis;

	internal static int Follow
	{
		get
		{
			return _follow;
		}
		set
		{
			_follow = value;
		}
	}

	internal static int RecorderSlot => Pending?.Header?.RecorderSlot ?? (-1);

	internal static bool Starting
	{
		get
		{
			bool flag = !_active;
			if (flag)
			{
				SoloDropState state = SoloDrop.State;
				bool flag2 = (uint)(state - 1) <= 4u;
				flag = flag2;
			}
			return flag;
		}
	}

	internal static UIText? Failure { get; private set; }

	internal static bool Preparing => _preparing;

	internal static bool Leaving { get; private set; }

	internal static void QueueTimelineJump(uint ms)
	{
		_queuedTimelineJump = ms;
	}

	internal static UIText? TakeFailure()
	{
		UIText? failure = Failure;
		Failure = null;
		return failure;
	}

	private static void Fail(string why, UIText? say = null)
	{
		Failure = say ?? UIText.Key("play.failed");
		Plugin.Logger.Error("The replay did not start: " + why);
	}

	internal static void Start(string path, bool directLive = false)
	{
		if (Starting)
		{
			return;
		}
		ReplayEntry replayEntry = (directLive ? ReplayLibrary.One(path, starred: false) : ReplayLibrary.Find(Plugin.ReplayFolder, path));
		if (replayEntry == null)
		{
			Fail("the recording " + Path.GetFileName(path) + " is not in the replay folder.");
			return;
		}
		if (replayEntry.Header == null)
		{
			if (replayEntry.Converting)
			{
				Failure = UIText.Key("short.converting");
				return;
			}
			string conversionError = replayEntry.ConversionError;
			if (conversionError != null)
			{
				Failure = UIText.Key("refuse.conversionfailed", conversionError);
			}
			else
			{
				Fail(replayEntry.Refusal ?? "the recording cannot be read.");
			}
			return;
		}
		ReplayHeader header = replayEntry.Header;
		string text = RundownNames.Refusal(replayEntry);
		if (text != null)
		{
			Fail("the recording's level is not installed: " + replayEntry.Level, UIText.Plain(text));
			return;
		}
		_relayPlayback = directLive;
		Pending = replayEntry;
		try
		{
			SoloDrop.Start(new LevelId(header.RundownId, header.Tier, header.Index), new LevelSeeds(header.BuildSeed, header.HostIdSeed, header.SessionSeed));
		}
		catch (Exception ex)
		{
			_relayPlayback = false;
			Pending = null;
			Fail(ex.Message);
		}
	}

	internal static void Entered()
	{
		if (Pending == null || _active)
		{
			return;
		}
		try
		{
			_stream = new FileStream(Pending.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			_timeline = new Timeline(ChunkLog.Open(_stream, 13u));
			_clock = new PlaybackClock(_timeline.DurationMs, _relayPlayback && !_timeline.Finished);
			_nextRelayRead = 0f;
			_cancelAnalysis = new CancellationTokenSource();
			_analysing = Analyse(Pending.Path, Pending.Header, _cancelAnalysis.Token);
			if (!_lateRegistered)
			{
				_lateRegistered = true;
				Frame.OnLateUpdate("NAinfini.ForgeReplay", Late);
			}
			_active = true;
			ReplayProbe.BeginPlayback();
			StallWatch.Begin();
			PlaybackHooks.Begin();
			_preparing = true;
			_leftElevator = false;
			_prepareFrom = Frame.UnscaledTime;
		}
		catch (Exception ex)
		{
			Fail("the recording could not be opened: " + ex.Message);
			Stop();
			Exit();
		}
	}

	internal static Task<Analysis> Analyse(string path, ReplayHeader header, CancellationToken cancel = default(CancellationToken))
	{
		string path2 = path;
		ReplayHeader header2 = header;
		System.Collections.Generic.Dictionary<ulong, bool> notable = new System.Collections.Generic.Dictionary<ulong, bool>();
		System.Collections.Generic.Dictionary<ulong, Hearing?> hearing = new System.Collections.Generic.Dictionary<ulong, Hearing?>();
		foreach (EnemyDataBlock allBlock in GameDataBlockBase<EnemyDataBlock>.GetAllBlocks())
		{
			notable[allBlock.persistentID] = Notable(allBlock.persistentID);
			hearing[allBlock.persistentID] = ReplayScreen.HearingOf(allBlock.persistentID);
		}
		bool exact = header2.RecorderIsHost;
		int recorder = header2.RecorderSlot;
		DamageData damage = DamageTables();
		return Task.Run(delegate
		{
			using FileStream stream = new FileStream(path2, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			bool value2;
			Hearing? value;
			return Analysis.Run(new Timeline(ChunkLog.Open(stream, 13u)), exact, recorder, (ulong id) => notable.TryGetValue(id, out value2) && value2, (ulong id) => (!hearing.TryGetValue(id, out value)) ? null : value, damage, header2.Players, cancel);
		}, cancel);
	}

	private static DamageData DamageTables()
	{
		System.Collections.Generic.Dictionary<ulong, GunDamage> guns = new System.Collections.Generic.Dictionary<ulong, GunDamage>();
		foreach (ArchetypeDataBlock allBlock in GameDataBlockBase<ArchetypeDataBlock>.GetAllBlocks())
		{
			guns[allBlock.persistentID] = new GunDamage(allBlock.Damage, allBlock.DamageFalloff.x, allBlock.DamageFalloff.y, allBlock.PrecisionDamageMulti, (int)allBlock.DamageBoosterEffect, allBlock.PiercingBullets, allBlock.Sentry_LongRangeThreshold, allBlock.Sentry_ShortRangeThreshold);
		}
		System.Collections.Generic.Dictionary<ulong, ulong> sentries = new System.Collections.Generic.Dictionary<ulong, ulong>();
		foreach (ArchetypeDataBlock allBlock2 in GameDataBlockBase<ArchetypeDataBlock>.GetAllBlocks())
		{
			if (allBlock2.DamageBoosterEffect == AgentModifier.SentryGunDamage)
			{
				sentries[(ulong)((allBlock2.ShotgunBulletCount > 0) ? 13 : ((allBlock2.FireMode == eWeaponFireMode.Auto) ? 11 : ((allBlock2.FireMode == eWeaponFireMode.Burst) ? 12 : 10)))] = allBlock2.persistentID;
			}
		}
		System.Collections.Generic.Dictionary<ulong, EnemyLimbs> enemies = new System.Collections.Generic.Dictionary<ulong, EnemyLimbs>();
		foreach (EnemyDataBlock allBlock3 in GameDataBlockBase<EnemyDataBlock>.GetAllBlocks())
		{
			EnemyBalancingDataBlock block = GameDataBlockBase<EnemyBalancingDataBlock>.GetBlock(allBlock3.BalancingDataId);
			if (block != null)
			{
				enemies[allBlock3.persistentID] = new EnemyLimbs(block.Health.WeakspotDamageMulti, block.Health.ArmorDamageMulti, block.AllowDamgeBonusFromBehind);
			}
		}
		System.Collections.Generic.Dictionary<uint, SwingDamage> swings = new System.Collections.Generic.Dictionary<uint, SwingDamage>();
		foreach (GearCategoryDataBlock allBlock4 in GameDataBlockBase<GearCategoryDataBlock>.GetAllBlocks())
		{
			MeleeArchetypeDataBlock block2 = GameDataBlockBase<MeleeArchetypeDataBlock>.GetBlock(allBlock4.MeleeArchetype);
			if (block2 != null)
			{
				MeleeAnimationSetDataBlock block3 = GameDataBlockBase<MeleeAnimationSetDataBlock>.GetBlock(block2.MeleeAnimationSet);
				if (block3 != null)
				{
					swings[allBlock4.persistentID] = new SwingDamage(block2.LightAttackDamage, block2.ChargedAttackDamage, block2.LightPrecisionMulti, block2.ChargedPrecisionMulti, block2.LightBackstabberMulti, block2.ChargedBackstabberMulti, block2.LightSleeperMulti, block2.ChargedSleeperMulti, block3.MaxDamageChargeTime, block2.CameraDamageRayLength + block2.AttackSphereRadius, block2.CanHitMultipleEnemies, block3.FPAttackMissRight.DamageStartTime, block3.FPAttackMissRight.DamageEndTime, block3.FPAttackChargeUpReleaseRight.DamageStartTime, block3.FPAttackChargeUpReleaseRight.DamageEndTime);
				}
			}
		}
		System.Collections.Generic.Dictionary<uint, int> boosters = new System.Collections.Generic.Dictionary<uint, int>();
		foreach (BoosterImplantEffectDataBlock allBlock5 in GameDataBlockBase<BoosterImplantEffectDataBlock>.GetAllBlocks())
		{
			boosters[allBlock5.persistentID] = (int)allBlock5.Effect;
		}
		GunDamage value5;
		EnemyLimbs value4;
		SwingDamage value3;
		int value2;
		ulong value;
		return new DamageData((ulong id) => (!guns.TryGetValue(id, out value5)) ? null : new GunDamage?(value5), (ulong id) => (!enemies.TryGetValue(id, out value4)) ? null : new EnemyLimbs?(value4), (uint id) => (!swings.TryGetValue(id, out value3)) ? null : new SwingDamage?(value3), (uint id) => (!boosters.TryGetValue(id, out value2)) ? null : new int?(value2), (ulong mode) => (!sentries.TryGetValue(mode, out value)) ? null : new ulong?(value));
	}

	private static bool Analysed()
	{
		if (_analysing == null)
		{
			return true;
		}
		if (!_analysing.IsCompleted)
		{
			return false;
		}
		Task<Analysis> analysing = _analysing;
		_analysing = null;
		try
		{
			_analysis = analysing.Result;
			Timeline source = _analysis.Source;
			if (source != null)
			{
				_timeline.AdoptLasting(source);
			}
			ReplayHeader header = Pending.Header;
			WarnContent(header);
			_follow = Math.Max(0, header.RecorderSlot);
			_startMs = LandedAt(_timeline, _follow);
			_timeline.Seek(_startMs);
			_clock.Seek(_startMs);
			System.Collections.Generic.List<EnemyAgent> list = new System.Collections.Generic.List<EnemyAgent>();
			ReadOnlySpan<EnemyAgent> live = ForgeCore.Enemies.Live;
			for (int i = 0; i < live.Length; i++)
			{
				EnemyAgent enemyAgent = live[i];
				if (enemyAgent != null)
				{
					list.Add(enemyAgent);
				}
			}
			foreach (EnemyAgent item in list)
			{
				try
				{
					item.Disable();
				}
				catch (Exception ex)
				{
					Plugin.Logger.ErrorOnce("A game-spawned enemy could not be disabled: " + ex.Message);
				}
			}
			Setter.Reset();
			EventPresenter.Reset();
			EventPresenter.Setter = Setter;
			GameVoices.Begin();
			EnvironmentView.Begin();
			EventPresenter.Jumped(_timeline.State);
			Observer.Enter();
			_prepareFrom = Frame.UnscaledTime;
			return true;
		}
		catch (Exception ex2)
		{
			Fail("the replay could not be opened: " + ex2);
			Stop();
			Exit();
			return false;
		}
	}

	private static void WarnContent(ReplayHeader header)
	{
		ContentDifference contentDifference = ContentDifference.Of(header.Content, Session.ContentHere());
		foreach (string item in contentDifference.Missing)
		{
			Skipped.Note("a content package of the recording is not installed; what it adds shows in the vanilla look", item);
		}
		foreach (string item2 in contentDifference.Changed)
		{
			Skipped.Note("a content package has other files than when recorded; what it adds may look different", item2);
		}
	}

	private static uint LandedAt(Timeline timeline, int slot)
	{
		timeline.Seek(0u);
		for (uint num = 0u; num <= 30000 && num < timeline.DurationMs; num += 100)
		{
			timeline.Advance(num, null);
			byte[] array = timeline.State.PlayerStatus[slot & 3];
			if (array != null)
			{
				PayloadReader payloadReader = new PayloadReader(array);
				payloadReader.U();
				if ((byte)payloadReader.U() != 15)
				{
					return num;
				}
			}
		}
		return 0u;
	}

	private static void Prepare()
	{
		float num = Frame.UnscaledTime - _prepareFrom;
		if (!_leftElevator)
		{
			PlayerAgent local = Players.Local;
			PlayerLocomotion playerLocomotion = ((local == null) ? null : local.Locomotion);
			bool flag = playerLocomotion == null || playerLocomotion.m_currentStateEnum == PlayerLocomotion.PLOC_State.InElevator;
			if (!flag || !(num < 60f))
			{
				if (flag)
				{
					Plugin.Logger.Error("The observer was still in the elevator after " + 60f + " s; the replay goes on.");
				}
				_prepareFrom = Frame.UnscaledTime;
				LeaveElevator();
			}
			return;
		}
		bool gearOn = FirstPerson.GearOn;
		if (gearOn || !(num < 30f))
		{
			if (!gearOn)
			{
				Plugin.Logger.Error("The replay started before the followed player's gear was on the observer.");
			}
			BeginPlayback();
		}
	}

	internal static (bool Landed, int Bodies, int BodiesWanted, int Gear, float Waited, float Limit) PrepareProgress()
	{
		int num = 0;
		int valueOrDefault = (Pending?.Header?.Players.Count).GetValueOrDefault();
		if (Pending?.Header != null)
		{
			foreach (PlayerEntry player in Pending.Header.Players)
			{
				if (Puppeteer.BodyOf(player.Slot) != null)
				{
					num++;
				}
			}
		}
		return (Landed: _leftElevator, Bodies: num, BodiesWanted: valueOrDefault, Gear: FirstPerson.GearDone, Waited: Frame.UnscaledTime - _prepareFrom, Limit: _leftElevator ? 30f : 60f);
	}

	internal static void SkipPreparing()
	{
		if (_preparing && _analysing == null)
		{
			if (!_leftElevator)
			{
				LeaveElevator();
			}
			BeginPlayback();
		}
	}

	private static void BeginPlayback()
	{
		_preparing = false;
		if (_relayPlayback)
		{
			uint durationMs = _timeline.DurationMs;
			Jump((durationMs > 2500) ? (durationMs - 2500) : 0u);
			ReplayCamera.SetMode(ViewMode.Free);
		}
		_clock.Play();
	}

	private static void LeaveElevator()
	{
		_leftElevator = true;
		try
		{
			ElevatorRide.DropinElevatorExit();
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("The elevator could not be sent away: " + ex.Message);
		}
	}

	private static bool Notable(ulong dataId)
	{
		return Kind(dataId).Notable;
	}

	internal static bool Boss(ulong dataId)
	{
		return Kind(dataId).Boss;
	}

	internal static bool Big(ulong dataId)
	{
		return Kind(dataId).Big;
	}

	private static (bool Notable, bool Boss, bool Big) Kind(ulong dataId)
	{
		if (NotableEnemies.TryGetValue(dataId, out (bool, bool, bool) value))
		{
			return value;
		}
		try
		{
			if (_scouts == null)
			{
				_scouts = new System.Collections.Generic.HashSet<uint>();
				foreach (EnemyPopulationDataBlock allBlock in GameDataBlockBase<EnemyPopulationDataBlock>.GetAllBlocks())
				{
					Il2CppSystem.Collections.Generic.List<EnemyRoleData>.Enumerator enumerator2 = allBlock.RoleDatas.GetEnumerator();
					while (enumerator2.MoveNext())
					{
						EnemyRoleData current = enumerator2.Current;
						if (current.Role == eEnemyRole.Scout)
						{
							_scouts.Add(current.Enemy);
						}
					}
				}
			}
			EnemyDataBlock block = GameDataBlockBase<EnemyDataBlock>.GetBlock((uint)dataId);
			if (block == null)
			{
				return default((bool, bool, bool));
			}
			float valueOrDefault = (GameDataBlockBase<EnemyBalancingDataBlock>.GetBlock(block.BalancingDataId)?.Health?.HealthMax).GetValueOrDefault();
			int enemyType = (int)block.EnemyType;
			return NotableEnemies[dataId] = (ReplayFeed.NotableKill(_scouts.Contains((uint)dataId), enemyType, valueOrDefault), ReplayFeed.Boss(enemyType, valueOrDefault), ReplayFeed.Big(enemyType));
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("An enemy's class could not be read: " + ex.Message);
			return default((bool, bool, bool));
		}
	}

	internal static bool StoppingExitScan(ChainedPuzzleInstance puzzle)
	{
		if (_exitScan != null)
		{
			return ExitPuzzles.Contains(puzzle.Pointer);
		}
		return false;
	}

	internal static void Exit()
	{
		if (Leaving)
		{
			return;
		}
		Leaving = true;
		_clock?.Pause();
		Freeze(frozen: false);
		try
		{
			if (GameStateManager.CurrentStateName == eGameStateName.InLevel && SNet.IsMaster && !Players.OtherHumanInLobby())
			{
				_exitScan = ExitScanSettleGate.Begin(delegate(string _, ChainedPuzzleInstance puzzle)
				{
					ExitPuzzles.Add(puzzle.Pointer);
				});
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("replay-exit-scan-failed: " + ex.Message);
		}
		FinishExit();
	}

	private static void FinishExit()
	{
		try
		{
			if (_exitScan != null && !_exitScan.ReadyToQuit())
			{
				return;
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("replay-exit-scan-failed: " + ex.Message);
		}
		_exitScan = null;
		ExitPuzzles.Clear();
		try
		{
			SNet.SessionHub.LeaveHub();
		}
		catch (Exception ex2)
		{
			Leaving = false;
			Plugin.Logger.Error("replay-exit-failed: " + ex2.Message);
		}
	}

	internal static void Stop()
	{
		Leaving = false;
		_queuedTimelineJump = null;
		_exitScan = null;
		ExitPuzzles.Clear();
		_preparing = false;
		if (!_active && Pending == null)
		{
			return;
		}
		if (_active)
		{
			ReplayProbe.EndPlayback();
		}
		Action[] array = new Action[19]
		{
			delegate
			{
				Freeze(frozen: false);
			},
			StallWatch.End,
			FirstPerson.Forget,
			RestoreFirstPerson,
			Puppeteer.ReportUnshown,
			Skipped.End,
			Carried.Clear,
			Recorded.Clear,
			Puppeteer.Clear,
			Observer.Exit,
			ReplayAssist.Reset,
			GameVoices.End,
			delegate
			{
				AudioKit.SilenceGame(silent: false);
			},
			EventPresenter.Reset,
			Setter.Reset,
			Listening.Reset,
			delegate
			{
				_cancelAnalysis?.Cancel();
			},
			delegate
			{
				_cancelAnalysis?.Dispose();
			},
			delegate
			{
				_stream?.Dispose();
			}
		};
		foreach (Action action in array)
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("A step of ending the replay failed: " + ex.Message);
			}
		}
		_cancelAnalysis = null;
		_stream = null;
		_timeline = null;
		_clock = null;
		_analysis = null;
		_analysing = null;
		Pending = null;
		_active = false;
		_relayPlayback = false;
	}

	internal static void Tick()
	{
		if (Leaving)
		{
			if (_exitScan != null && GameStateManager.CurrentStateName == eGameStateName.InLevel)
			{
				FinishExit();
			}
			return;
		}
		if (Pending != null && !_active && SoloDrop.State == SoloDropState.Failed)
		{
			Pending = null;
			Fail(SoloDrop.Failure);
		}
		if (!_active || _timeline == null || _clock == null)
		{
			return;
		}
		StallWatch.Step("tick: refresh live data", _frozen);
		if (_relayPlayback && !_timeline.Finished && Frame.UnscaledTime >= _nextRelayRead)
		{
			_nextRelayRead = Frame.UnscaledTime + 0.5f;
			try
			{
				_timeline.Refresh();
				_clock.Extend(_timeline.DurationMs);
			}
			catch (IOException ex)
			{
				Plugin.Logger.ErrorOnce("The live recording cannot be read: " + ex.Message);
			}
		}
		StallWatch.Step("tick: analyse recording", _frozen);
		if (!Analysed())
		{
			return;
		}
		if (_preparing)
		{
			Prepare();
		}
		if (!_preparing)
		{
			uint? queuedTimelineJump = _queuedTimelineJump;
			if (queuedTimelineJump.HasValue)
			{
				uint valueOrDefault = queuedTimelineJump.GetValueOrDefault();
				_queuedTimelineJump = null;
				uint num = Math.Clamp(valueOrDefault, Math.Min(_startMs, _clock.DurationMs), _clock.DurationMs);
				if (num != _clock.PositionMs)
				{
					Jump(num);
				}
			}
		}
		_clock.Advance(Frame.UnscaledDeltaTime);
		StallWatch.Step("tick: advance timeline events", _frozen);
		_timeline.Advance(_clock.PositionMs, OnEvent);
		StallWatch.Step("tick: flush effects and sound", _frozen);
		EventPresenter.Flush();
		StallWatch.Step("tick: wake deferred doors", _frozen);
		Setter.WakeDoors();
		StallWatch.Step("tick: poses, terminals and flights", _frozen);
		ShownPoses.Frame(_clock.PositionMs);
		Terminals.Frame(_clock.PositionMs);
		Flights.Frame(_clock.PositionMs);
	}

	internal static void Jump(uint ms)
	{
		_clock.Seek(Math.Max(ms, _startMs));
		StallWatch.Step("seek: decode keyframe", _frozen);
		_timeline.Seek(_clock.PositionMs);
		StallWatch.Step("seek: restore world", _frozen);
		EventPresenter.Jumped(_timeline.State);
		StallWatch.Step("seek: rebuild puppets", _frozen);
		Puppeteer.Jumped();
		ReplayCamera.Snap();
		_clearEffects = true;
		_jumpedAt = Frame.UnscaledTime;
	}

	internal static bool GameMenuOpen()
	{
		return GuiManager.MainMenuLayer?.IsVisible() ?? false;
	}

	private static void Freeze(bool frozen)
	{
		if (frozen == _frozen)
		{
			return;
		}
		_frozen = frozen;
		try
		{
			StallWatch.Step(frozen ? "pause: time scale 0" : "resume: time scale", frozen);
			float timeScale = Time.timeScale;
			if (frozen)
			{
				_scaleBefore = ((timeScale > 0f) ? timeScale : 1f);
			}
			Time.timeScale = (frozen ? 0f : _scaleBefore);
			Plugin.Notice("Replay " + (frozen ? "paused" : "resumed") + " at frame " + Frame.Count + ": time scale " + Log.Num(timeScale) + " -> " + Log.Num(Time.timeScale) + ".");
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The world could not be " + (frozen ? "frozen for the pause" : "let go after the pause") + ": " + ex.Message);
		}
	}

	private static void ClearEffects()
	{
		if (!_clearEffects || Frame.UnscaledTime - _jumpedAt < 0.15f)
		{
			return;
		}
		_clearEffects = false;
		try
		{
			foreach (ParticleSystem item in UnityEngine.Object.FindObjectsOfType<ParticleSystem>())
			{
				if (item != null && item.isPlaying)
				{
					item.Clear(withChildren: false);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The effects of the moment left could not be cleared after a jump: " + ex.Message);
		}
	}

	private static void OnEvent(Record record)
	{
		if (record.EventType == 2)
		{
			PayloadReader payloadReader = new PayloadReader(record.Payload);
			Puppeteer.EnemyEnded((int)payloadReader.U(), payloadReader.U() == 1);
		}
		EventPresenter.Present(record, _timeline.State, _clock.Speed);
		FirstPerson.Event(record, _follow);
	}

	private static void Late()
	{
		if (Leaving || !_active || _timeline == null || _clock == null || _analysing != null)
		{
			return;
		}
		try
		{
			float unscaledDeltaTime = Frame.UnscaledDeltaTime;
			Freeze(!_clock.Playing && !_preparing && !GameMenuOpen() && !FirstPerson.Settling);
			StallWatch.Step("late: game sound", _frozen);
			AudioKit.SilenceGame(_frozen || (_clock.Playing && PlaybackClock.Tier(_clock.Speed) == SoundTier.Mute));
			StallWatch.Step("late: effects and observer", _frozen);
			ClearEffects();
			bool active = FirstPerson.Active;
			if (!active)
			{
				FirstPerson.Reset();
			}
			HideObserver(active);
			if (!_preparing || _leftElevator)
			{
				Recorded.Read(_clock.PositionMs, Pending.Header.Players);
				if (_preparing || active)
				{
					FirstPerson.Keep(_timeline.State, _follow, Pending.Header.Players);
				}
				Vector3? view = ((ReplayCamera.Mode == ViewMode.Free) ? new Vector3?(ReplayCamera.Shown) : null);
				bool eyes = ReplayCamera.Mode == ViewMode.Eye || FirstPerson.Active;
				StallWatch.Step("late: puppets", _frozen);
				Puppeteer.Sync(_timeline.State, _clock.PositionMs, _follow, eyes, view, _clock.Playing ? _clock.Speed : 0f, unscaledDeltaTime, Pending.Header.Players);
				Carried.Frame(_timeline.State);
				if (Frame.UnscaledTime >= _nextSweep)
				{
					_nextSweep = Frame.UnscaledTime + 1f;
					Observer.Sweep();
				}
				ReplayAssist.Frame(_follow, ReplayCamera.Mode == ViewMode.Eye || FirstPerson.Active);
				StallWatch.Step("late: room tone", _frozen);
				Listening.Frame();
				StallWatch.Step("late done: the game's own code runs until the next tick", _frozen);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("Placing the replay puppets failed: " + ex);
		}
	}

	private static void HideObserver(bool eyes)
	{
		PlayerAgent local = Players.Local;
		if (local == null)
		{
			return;
		}
		FirstPersonItemHolder fPItemHolder = local.FPItemHolder;
		if ((object)fPItemHolder == null || fPItemHolder == null)
		{
			return;
		}
		float unscaledTime = Frame.UnscaledTime;
		Transform transform = fPItemHolder.transform;
		if (unscaledTime >= _nextWield)
		{
			_nextWield = unscaledTime + 0.2f;
			PlayerInventoryBase inventory = local.Inventory;
			int num = ((inventory == null) ? (-1) : ((int)inventory.WieldedSlot));
			if (num != _wielded)
			{
				_wielded = num;
				_heldHotUntil = unscaledTime + 1f;
				_nextHeld = 0f;
				_nextBody = 0f;
			}
		}
		if (unscaledTime >= _nextBody)
		{
			_nextBody = unscaledTime + 5f;
			foreach (Renderer componentsInChild in local.GetComponentsInChildren<Renderer>(includeInactive: false))
			{
				if (componentsInChild != null && componentsInChild.enabled && !componentsInChild.transform.IsChildOf(transform))
				{
					HiddenBody.Hide(componentsInChild);
				}
			}
			Transform transform2 = transform.root.Find("FlatTransform");
			if (transform2 != null)
			{
				for (int i = 0; i < transform2.childCount; i++)
				{
					Transform child = transform2.GetChild(i);
					if (child.name.StartsWith("PlayerCharacter_rig", StringComparison.Ordinal))
					{
						HiddenBody.Hide(child.GetComponentsInChildren<Renderer>(includeInactive: false));
					}
				}
			}
		}
		if (eyes && FirstPerson.HoldsRecorded(local.Inventory))
		{
			HiddenHeld.Restore();
		}
		else if (!(unscaledTime < _nextHeld))
		{
			_nextHeld = unscaledTime + ((eyes && unscaledTime < _heldHotUntil) ? 0.1f : 1f);
			HiddenHeld.Hide(fPItemHolder.GetComponentsInChildren<Renderer>(includeInactive: false));
		}
	}

	private static void RestoreFirstPerson()
	{
		HiddenBody.Restore();
		HiddenHeld.Restore();
	}
}
