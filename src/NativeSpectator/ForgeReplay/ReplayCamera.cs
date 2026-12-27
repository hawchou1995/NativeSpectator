using System;
using System.Collections.Generic;
using HawReplayFoundation;
using HawReplayUI;
using UnityEngine;

namespace ForgeReplay;

internal static class ReplayCamera
{
	private const float FollowUp = 0.45f;

	private const float Fast = 4f;

	private const float LookScale = 1f;

	private const float EyeForward = 0.12f;

	private const float GlideSeconds = 0.45f;

	private const float GlideFarthest = 25f;

	private const float OrbitTilt = 8f;

	private const float SlowestFree = 1.5f;

	private const float FastestFree = 48f;

	private const float NearestFollow = 1.5f;

	private const float FarthestFollow = 8f;

	private static readonly InputAction[] Blocked = new InputAction[29]
	{
		InputAction.LookHorizontal,
		InputAction.LookVertical,
		InputAction.MoveHorizontal,
		InputAction.MoveVertical,
		InputAction.Jump,
		InputAction.Run,
		InputAction.Crouch,
		InputAction.Fire,
		InputAction.Aim,
		InputAction.Reload,
		InputAction.Use,
		InputAction.Melee,
		InputAction.ScrollItems,
		InputAction.SelectStandard,
		InputAction.SelectSpecial,
		InputAction.SelectMelee,
		InputAction.SelectTool,
		InputAction.SelectConsumable,
		InputAction.SelectResourcePack,
		InputAction.SelectHackingTool,
		InputAction.ToggleGear,
		InputAction.Flashlight,
		InputAction.ToggleMap,
		InputAction.ToggleObjectives,
		InputAction.NavMarkerPing,
		InputAction.UseOnAlly,
		InputAction.ToggleCommunicationMenu,
		InputAction.ShowTeammateInfo,
		InputAction.MenuToggle
	};

	private static CameraLease? _view;

	private static InputLease? _input;

	private static PointerToggle? _pointer;

	private static bool _late;

	private static bool _placed;

	private static float _yaw;

	private static float _pitch;

	private static float _height = 18f;

	private static float _speed = 6f;

	private static float _distance = 3.2f;

	private static float _orbitYaw;

	private static float _orbitPitch;

	private static float _glide = 1f;

	private static float _heading;

	private static float _clear;

	private static Vector3 _free;

	private static Vector3 _shown;

	private static Vector3 _velocity;

	private static Vector3 _glideFrom;

	private static Quaternion _shownTurn = Vec.Identity;

	private static Quaternion _glideTurn = Vec.Identity;

	private static ViewMode _lastMode;

	private static int _lastSlot = -1;

	private const float EnemyEye = 1.2f;

	private static readonly CameraPath Path = new CameraPath();

	private static float _pathAt = -1f;

	private static readonly List<int> Ranked = new List<int>();

	private static bool _menuDown;

	private static (float Speed, bool Playing)? _fastFrom;

	private static float _rewindAt;

	private static bool _behind;

	private static bool _snap;

	internal static ViewMode Mode { get; private set; } = ViewMode.Orbit;

	internal static int Enemy { get; private set; } = -1;

	internal static int Target
	{
		get
		{
			if (Enemy < 0)
			{
				return Replayer.Follow;
			}
			return Enemy;
		}
	}

	internal static bool Flying => _pathAt >= 0f;

	internal static bool Ui => _pointer?.Using ?? false;

	internal static bool Eyes
	{
		get
		{
			if (_view != null && Mode == ViewMode.Eye)
			{
				return Enemy < 0;
			}
			return false;
		}
	}

	internal static Vector3 Shown => _shown;

	internal static Quaternion ShownTurn => _shownTurn;

	internal static void WatchEnemy(int entity, bool byHand = true)
	{
		if (entity >= 4)
		{
			if (byHand && Mode == ViewMode.Free)
			{
				SetMode(ViewMode.Orbit);
			}
			Enemy = entity;
		}
	}

	internal static void StopEnemy()
	{
		Enemy = -1;
	}

	private static void NextEnemy()
	{
		Timeline track = Replayer.Track;
		if (track != null)
		{
			WorldState state = track.State;
			Vector3 vector = _shownTurn * Vec.Forward;
			int num = EnemyPick.Aimed(state, _shown.x, _shown.y, _shown.z, vector.x, vector.y, vector.z);
			if (num < 0 || num == Enemy)
			{
				ref Pose reference = ref state.Poses[Target];
				Vector3 vector2 = (reference.Present ? new Vector3(reference.X, reference.Y, reference.Z) : _shown);
				EnemyPick.Ranked(state, vector2.x, vector2.y, vector2.z, Replayer.Big, Ranked);
				num = EnemyPick.Next(Ranked, Enemy);
			}
			if (num < 0)
			{
				ReplayScreen.Notice("enemy.none");
				return;
			}
			WatchEnemy(num);
			ReplayScreen.ManualChoice();
		}
	}

	private static void PathKeys()
	{
		if (ReplayKeys.Pressed(ReplayKeys.PathMark))
		{
			PathMark();
		}
		if (ReplayKeys.Pressed(ReplayKeys.PathClear))
		{
			PathClear();
		}
		if (ReplayKeys.Pressed(ReplayKeys.PathPlay))
		{
			PathPlay();
		}
	}

	private static void PathMark()
	{
		if (Mode != 0)
		{
			ReplayScreen.Notice("path.freeonly");
			return;
		}
		Path.Add(_free.x, _free.y, _free.z, _yaw, _pitch, _speed);
		ReplayScreen.Notice("path.marked", Path.Keys.Count);
	}

	private static void PathClear()
	{
		Path.Clear();
		_pathAt = -1f;
		ReplayScreen.Notice("path.cleared");
	}

	private static void PathPlay()
	{
		if (Flying)
		{
			_pathAt = -1f;
			return;
		}
		if (Path.Keys.Count < 2)
		{
			ReplayScreen.Notice("path.few");
			return;
		}
		SetMode(ViewMode.Free);
		_pathAt = 0f;
	}

	internal static string Film(string action)
	{
		if (_view == null)
		{
			return "no replay";
		}
		switch (action.ToLowerInvariant())
		{
		case "mark":
			PathMark();
			break;
		case "clear":
			PathClear();
			break;
		case "play":
		case "stop":
			PathPlay();
			break;
		default:
			return "no film action " + action + "; one of mark, play, stop, clear, state";
		case "state":
			break;
		}
		return "film points=" + Path.Keys.Count + " flying=" + (Flying ? "yes" : "no") + " view=" + Mode;
	}

	internal static void Land()
	{
		_pathAt = -1f;
	}

	internal static void On()
	{
		Mode = ViewMode.Orbit;
		Enemy = -1;
		Path.Clear();
		_pathAt = -1f;
		_placed = false;
		_height = 18f;
		_distance = 3.2f;
		_orbitYaw = (_orbitPitch = 0f);
		_velocity = Vec.Zero;
		_glide = 1f;
		_lastSlot = -1;
		if (_pointer == null)
		{
			_pointer = HudPointer.Toggle("NAinfini.ForgeReplay");
		}
		_pointer.Enabled = true;
		_view = CameraLease.Take("NAinfini.ForgeReplay");
		_input = InputLease.Take("NAinfini.ForgeReplay");
		_input.Block(Blocked);
		if (!_late)
		{
			_late = true;
			Frame.OnLateUpdate("NAinfini.ForgeReplay", Late);
		}
	}

	internal static void Off()
	{
		_view?.Dispose();
		_view = null;
		_input?.Dispose();
		_input = null;
		if (_pointer != null)
		{
			_pointer.Enabled = false;
		}
	}

	internal static void Keys(bool[] present, PlaybackClock clock)
	{
		if (_view == null)
		{
			return;
		}
		if (_menuDown)
		{
			_menuDown = false;
			_input?.Release(InputAction.MenuToggle, requireConsumed: false);
		}
		if (ReplayKeys.Pressed(ReplayKeys.Play))
		{
			clock.Toggle();
		}
		if (ReplayKeys.Pressed(ReplayKeys.Forward))
		{
			Replayer.Jump(clock.PositionMs + 5000);
		}
		if (ReplayKeys.Pressed(ReplayKeys.Back))
		{
			Replayer.Jump((clock.PositionMs > 5000) ? (clock.PositionMs - 5000) : 0u);
		}
		if (ReplayKeys.Pressed(ReplayKeys.FastForward))
		{
			_fastFrom = (clock.Speed, clock.Playing);
			SetSpeed(clock, 4f);
			clock.Play();
		}
		if (ReplayKeys.Released(ReplayKeys.FastForward))
		{
			(float, bool)? fastFrom = _fastFrom;
			if (fastFrom.HasValue)
			{
				(float, bool) valueOrDefault = fastFrom.GetValueOrDefault();
				_fastFrom = null;
				SetSpeed(clock, valueOrDefault.Item1);
				if (!valueOrDefault.Item2)
				{
					clock.Pause();
				}
			}
		}
		if (ReplayKeys.Held(ReplayKeys.Rewind) && Frame.UnscaledTime >= _rewindAt)
		{
			_rewindAt = Frame.UnscaledTime + 0.25f;
			Replayer.Jump((clock.PositionMs > 5000) ? (clock.PositionMs - 5000) : 0u);
		}
		if (ReplayKeys.Pressed(ReplayKeys.ToStart))
		{
			Replayer.Jump(0u);
		}
		if (ReplayKeys.Pressed(ReplayKeys.ToEnd))
		{
			Replayer.Jump((clock.DurationMs > 500) ? (clock.DurationMs - 500) : 0u);
		}
		if (ReplayKeys.Pressed(ReplayKeys.Faster))
		{
			clock.ChangeSpeed(1);
		}
		if (ReplayKeys.Pressed(ReplayKeys.Slower))
		{
			clock.ChangeSpeed(-1);
		}
		if (ReplayKeys.Pressed(ReplayKeys.FrameForward))
		{
			clock.Step(1);
		}
		if (ReplayKeys.Pressed(ReplayKeys.FrameBack))
		{
			clock.Step(-1);
			Replayer.Jump(clock.PositionMs);
		}
		for (int i = 0; i < 4; i++)
		{
			if (ReplayKeys.Pressed(ReplayKeys.Watch[i]) && present[i])
			{
				Select(i);
			}
		}
		if (ReplayKeys.Pressed(ReplayKeys.PlayerPreviousKey))
		{
			Cycle(present, -1);
		}
		if (ReplayKeys.Pressed(ReplayKeys.PlayerNextKey))
		{
			Cycle(present, 1);
		}
		if (ReplayKeys.Pressed(ReplayKeys.CameraNextKey))
		{
			SetMode(ReplayView.NextPersonView(Mode));
		}
		bool flag = !Ui || !ReplayScreen.PointerNearHud;
		if (flag && ReplayKeys.Pressed(ReplayKeys.CameraNext) && Ui)
		{
			int num = ReplayScreen.EnemyUnderPointer();
			if (num >= 0)
			{
				WatchEnemy(num);
				ReplayScreen.ManualChoice();
				goto IL_02af;
			}
		}
		if (flag && ReplayKeys.Pressed(ReplayKeys.CameraNext))
		{
			SetMode(ReplayView.NextPersonView(Mode));
		}
		goto IL_02af;
		IL_02af:
		if (flag && ReplayKeys.Pressed(ReplayKeys.PlayerNext))
		{
			Cycle(present, 1);
		}
		if (flag && ReplayKeys.Pressed(ReplayKeys.PlayerPrevious))
		{
			Cycle(present, -1);
		}
		if (flag && ReplayKeys.Pressed(ReplayKeys.Reset))
		{
			Reset();
		}
		if (ReplayKeys.Pressed(ReplayKeys.Free))
		{
			ToggleView(ViewMode.Free);
		}
		if (ReplayKeys.Pressed(ReplayKeys.Above))
		{
			SetMode((Mode == ViewMode.Overhead) ? ViewMode.Orbit : ViewMode.Overhead);
		}
		if (ReplayKeys.Pressed(ReplayKeys.Auto))
		{
			ReplayScreen.ToggleAuto();
		}
		if (ReplayKeys.Pressed(ReplayKeys.Enemy))
		{
			NextEnemy();
		}
		PathKeys();
	}

	internal static void GameMenu()
	{
		if (_input != null && !Replayer.GameMenuOpen())
		{
			_input.Press(InputAction.MenuToggle);
			_menuDown = true;
		}
	}

	private static void SetSpeed(PlaybackClock clock, float speed)
	{
		int num = Array.IndexOf(PlaybackClock.Speeds, speed);
		int num2 = Array.IndexOf(PlaybackClock.Speeds, clock.Speed);
		if (num >= 0 && num2 >= 0)
		{
			clock.ChangeSpeed(num - num2);
		}
	}

	internal static void Reset()
	{
		SetMode(ViewMode.Orbit);
		_distance = 3.2f;
		_orbitPitch = 0f;
		_behind = true;
	}

	internal static void Snap()
	{
		_snap = true;
	}

	internal static void PlaceFree(Vector3 at, float yaw, float pitch)
	{
		SetMode(ViewMode.Free);
		_free = at;
		_yaw = yaw;
		_pitch = pitch;
		_velocity = Vec.Zero;
		_snap = true;
	}

	internal static void Select(int slot)
	{
		if (slot != Replayer.Follow && Mode != ViewMode.Orbit)
		{
			_orbitYaw = (_orbitPitch = 0f);
		}
		SetMode(ReplayView.Select(Mode, Replayer.Follow, slot));
		Replayer.Follow = slot;
		Enemy = -1;
		ReplayScreen.ManualChoice();
	}

	private static void Watch(int slot)
	{
		if (slot != Replayer.Follow || Enemy >= 0)
		{
			if (Mode != ViewMode.Orbit)
			{
				_orbitYaw = (_orbitPitch = 0f);
			}
			SetMode(ReplayView.Select(Mode, Replayer.Follow, slot));
			Replayer.Follow = slot;
			Enemy = -1;
			ReplayScreen.ManualChoice();
		}
	}

	internal static void ToggleView(ViewMode mode)
	{
		SetMode((Mode == mode) ? ViewMode.Orbit : mode);
	}

	internal static void SetMode(ViewMode mode)
	{
		bool flag = ((mode == ViewMode.Free || mode == ViewMode.Orbit) ? true : false);
		Vector3 vector = ((flag && Mode != mode) ? _shownTurn.eulerAngles : default(Vector3));
		if (mode == ViewMode.Free && Mode != 0)
		{
			_free = _shown;
			_yaw = vector.y;
			_pitch = ((vector.x > 180f) ? (vector.x - 360f) : vector.x);
			_velocity = Vec.Zero;
		}
		if (mode == ViewMode.Eye)
		{
			Enemy = -1;
		}
		if (mode == ViewMode.Orbit && Mode != ViewMode.Orbit)
		{
			_orbitYaw = vector.y;
			_orbitPitch = Mathf.Clamp(((vector.x > 180f) ? (vector.x - 360f) : vector.x) - 8f, -35f, 60f);
		}
		Mode = mode;
	}

	internal static void SetUi(bool ui)
	{
		_pointer?.Set(ui);
	}

	internal static void Wheel(float notches)
	{
		if (notches != 0f)
		{
			switch (Mode)
			{
			case ViewMode.Free:
				_speed = Mathf.Clamp(_speed * Mathf.Pow(1.25f, notches), 1.5f, 48f);
				break;
			case ViewMode.Overhead:
				_height = Mathf.Clamp(_height - notches * 2f, 6f, 60f);
				break;
			case ViewMode.Follow:
			case ViewMode.Orbit:
				_distance = Mathf.Clamp(_distance - notches * 0.4f, 1.5f, 8f);
				break;
			case ViewMode.Eye:
				break;
			}
		}
	}

	internal static void Cycle(bool[] present, int direction)
	{
		Watch(ReplayView.Next(present, Replayer.Follow, direction));
	}

	internal static bool EyePose(out Vector3 position, out Quaternion turn)
	{
		position = default(Vector3);
		turn = default(Quaternion);
		Timeline track = Replayer.Track;
		PlaybackClock clock = Replayer.Clock;
		if (track == null || clock == null || _glide < 1f || Mode != ViewMode.Eye || Enemy >= 0)
		{
			return false;
		}
		int follow = Replayer.Follow;
		if (!track.State.Shown(follow, clock.PositionMs, out var x, out var y, out var z, out var qx, out var qy, out var qz, out var qw))
		{
			return false;
		}
		turn = new Quaternion(qx, qy, qz, qw);
		position = new Vector3(x, y, z) + Vec.Up * ReplayView.EyeHeight(Locomotion(track.State.PlayerStatus[follow])) + turn * Vec.Forward * 0.12f;
		return true;
	}

	private static void Late()
	{
		if (_view == null || !Replayer.Active)
		{
			return;
		}
		try
		{
			Place();
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("Placing the replay camera failed: " + ex);
		}
	}

	private static float Heading(Vector3 forward)
	{
		float num = Mathf.Atan2(forward.x, forward.z) * 57.29578f;
		if (!(num < 0f))
		{
			return num;
		}
		return num + 360f;
	}

	private static void Place()
	{
		Timeline track = Replayer.Track;
		PlaybackClock clock = Replayer.Clock;
		CameraLease view = _view;
		if (track == null || clock == null || view == null)
		{
			return;
		}
		float num = Math.Min(Frame.UnscaledDeltaTime, 0.1f);
		WorldState state = track.State;
		int num2 = Replayer.Follow;
		int num3 = Enemy;
		float x;
		float y;
		float z;
		float qx;
		float qy;
		float qz;
		float qw;
		bool flag = state.Shown((num3 >= 4) ? num3 : num2, clock.PositionMs, out x, out y, out z, out qx, out qy, out qz, out qw);
		if (num3 >= 4 && !flag)
		{
			num3 = (Enemy = -1);
			flag = state.Shown(num2, clock.PositionMs, out x, out y, out z, out qx, out qy, out qz, out qw);
		}
		if (!flag)
		{
			for (int i = 0; i < 4; i++)
			{
				if (flag)
				{
					break;
				}
				if (state.Poses[i].Present && state.Shown(i, clock.PositionMs, out x, out y, out z, out qx, out qy, out qz, out qw))
				{
					flag = true;
					num2 = (Replayer.Follow = i);
				}
			}
		}
		Vector3 vector = new Vector3(x, y, z);
		Quaternion quaternion = new Quaternion(qx, qy, qz, qw);
		int num6 = ((num3 >= 0) ? num3 : num2);
		ViewMode viewMode = ((num3 >= 0 && Mode == ViewMode.Eye) ? ViewMode.Follow : Mode);
		if (Flying && Mode != 0)
		{
			_pathAt = -1f;
		}
		float num7 = ((num3 >= 0) ? 1.2f : ReplayView.EyeHeight(Locomotion(state.PlayerStatus[num2])));
		if (!flag && !_placed)
		{
			return;
		}
		if (!flag && Mode != 0)
		{
			SetMode(ViewMode.Free);
		}
		if (flag && !_placed && Mode == ViewMode.Free)
		{
			_free = vector + Vec.Up * 2f;
			_yaw = Heading(quaternion * Vec.Forward);
			_pitch = 0f;
		}
		if (!Ui || !ReplayScreen.WheelTaken)
		{
			Wheel(UnityEngine.Input.mouseScrollDelta.y);
		}
		Vector3 vector4;
		Quaternion quaternion2;
		bool flag2;
		Vector3 vector2;
		float y2;
		float num8;
		int num9;
		float heading;
		Vector3 vector5;
		float num10;
		Vector3 vector6;
		Vector3 vector7;
		Vector3 vector8;
		float num11;
		float num12;
		RaycastHit hitInfo;
		Vector3 vector9;
		switch (viewMode)
		{
		case ViewMode.Eye:
			vector4 = vector + Vec.Up * num7 + quaternion * Vec.Forward * 0.12f;
			quaternion2 = quaternion;
			break;
		case ViewMode.Overhead:
			vector4 = vector + Vec.Up * _height;
			quaternion2 = Quaternion.Euler(90f, 0f, 0f);
			break;
		case ViewMode.Free:
		{
			Vector3 b = Vec.Zero;
			if (Flying && Path.Sample(_pathAt, out var x2, out var y3, out var z2, out var yaw, out var pitch))
			{
				_pathAt += num;
				_free = new Vector3(x2, y3, z2);
				_yaw = yaw;
				_pitch = pitch;
				_velocity = Vec.Zero;
				if (_pathAt > Path.Seconds)
				{
					_pathAt = -1f;
				}
			}
			else if (!Ui)
			{
				_yaw += InputLease.Axis(InputAction.LookHorizontal) * 1f;
				_pitch = Mathf.Clamp(_pitch - InputLease.Axis(InputAction.LookVertical) * 1f, -89f, 89f);
				Vector3 vector10 = new Vector3(Mathf.Clamp(InputLease.Axis(InputAction.MoveHorizontal), -1f, 1f), 0f, Mathf.Clamp(InputLease.Axis(InputAction.MoveVertical), -1f, 1f));
				float num13 = (ReplayKeys.HeldAnyModifiers(ReplayKeys.Rise) ? 1f : 0f) - (ReplayKeys.HeldAnyModifiers(ReplayKeys.Sink) ? 1f : 0f);
				b = (Quaternion.Euler(_pitch, _yaw, 0f) * vector10 + Vec.Up * num13) * _speed * (ReplayKeys.HeldAnyModifiers(ReplayKeys.Fast) ? 4f : 1f);
			}
			_velocity = Vector3.Lerp(_velocity, b, 1f - Mathf.Exp(-12f * num));
			_free += _velocity * num;
			vector4 = _free;
			quaternion2 = Quaternion.Euler(_pitch, _yaw, 0f);
			break;
		}
		default:
			{
				flag2 = viewMode == ViewMode.Follow;
				if (!Ui && !flag2)
				{
					_orbitYaw += InputLease.Axis(InputAction.LookHorizontal) * 1f;
					_orbitPitch = Mathf.Clamp(_orbitPitch - InputLease.Axis(InputAction.LookVertical) * 1f, -35f, 60f);
				}
				vector2 = vector + Vec.Up * num7;
				Vector3 vector3 = quaternion * Vec.Forward;
				y2 = vector3.y;
				vector3.y = 0f;
				num8 = ((Vec.SqrLength(vector3) > 0.0001f) ? Heading(vector3) : 0f);
				if (_placed && !_snap && _lastMode == viewMode)
				{
					num9 = ((_lastSlot == num6) ? 1 : 0);
					if (num9 != 0)
					{
						heading = Mathf.LerpAngle(_heading, num8, 1f - Mathf.Exp(-12f * num));
						goto IL_054e;
					}
				}
				else
				{
					num9 = 0;
				}
				heading = num8;
				goto IL_054e;
			}
			IL_054e:
			_heading = heading;
			if ((!_placed || _behind) && viewMode == ViewMode.Orbit)
			{
				_orbitYaw = num8;
				_behind = false;
			}
			vector5 = (flag2 ? Quaternion.Euler(8f, _heading, 0f) : Quaternion.Euler(8f + _orbitPitch, _orbitYaw, 0f)) * Vec.Forward;
			vector6 = Vec.Of(vector5.x, 0f, vector5.z);
			num10 = Vec.Length(vector6);
			vector6 = ((num10 > 1E-05f) ? (vector6 / num10) : Vec.Zero);
			vector7 = vector2 - vector5 * _distance + Vec.Up * 0.45f;
			vector8 = vector7 - vector2;
			num11 = Vec.Length(vector8);
			num12 = (Physics.SphereCast(vector2, 0.2f, vector8 / num11, out hitInfo, num11, LayerManager.MASK_WORLD) ? Math.Max(0.3f, hitInfo.distance) : num11);
			_clear = ((num9 != 0) ? Mathf.Lerp(_clear, num12, 1f - Mathf.Exp(((num12 < _clear) ? (-25f) : (-3f)) * num)) : num12);
			vector9 = vector2 + vector8 / num11 * Math.Min(_clear, num11);
			vector4 = ((num9 != 0) ? Vector3.Lerp(_shown, vector9, 1f - Mathf.Exp(-12f * num)) : vector9);
			quaternion2 = (flag2 ? Quaternion.Euler(Mathf.Clamp((0f - Mathf.Asin(Mathf.Clamp(y2, -1f, 1f))) * 57.29578f, -60f, 60f), _heading, 0f) : Quaternion.LookRotation(vector2 + vector6 * 1.5f - vector7));
			break;
		}
		if (_placed && (viewMode != _lastMode || num6 != _lastSlot) && Vector3.Distance(_shown, vector4) < 25f)
		{
			_glide = 0f;
			_glideFrom = _shown;
			_glideTurn = _shownTurn;
		}
		else if (_placed && (viewMode != _lastMode || num6 != _lastSlot))
		{
			_glide = 1f;
		}
		_lastMode = viewMode;
		_lastSlot = num6;
		if (_snap)
		{
			_snap = false;
			_glide = 1f;
		}
		if (_glide < 1f)
		{
			_glide = Math.Min(1f, _glide + num / 0.45f);
			float t = Ease.Smoothstep(_glide);
			vector4 = Vector3.Lerp(_glideFrom, vector4, t);
			quaternion2 = Quaternion.Slerp(_glideTurn, quaternion2, t);
		}
		view.Look(vector4, quaternion2, (flag && Mode != 0) ? new Vector3?(vector + Vec.Up) : null);
		if (viewMode == ViewMode.Eye)
		{
			FirstPerson.Frame(vector4, quaternion2, state, num2, clock.PositionMs, Replayer.Pending.Header.Players, num);
		}
		_shown = vector4;
		_shownTurn = quaternion2;
		_placed = true;
	}

	private static int Locomotion(byte[]? status)
	{
		if (status == null)
		{
			return 0;
		}
		PayloadReader payloadReader = new PayloadReader(status);
		payloadReader.U();
		return (int)payloadReader.U();
	}
}
