using System;
using System.Collections.Generic;
using CharacterDestruction;
using CullingSystem;
using Enemies;
using ForgeCore;
using ForgeUI;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

internal static class OutlineDraw
{
	private struct Body
	{
		public System.IntPtr Pointer;

		public GameObject Root;

		public EnemyAgent? Agent;

		public C_MovingCuller? Culler;

		public EnemyAI? AI;

		public EnemyLocomotion? Locomotion;

		public Transform Transform;

		public Renderer[]? Renderers;

		public GameObject[]? Objects;

		public int[]? Submeshes;

		public bool[]? Cut;

		public Matrix4x4[]? CutMtx;

		public Vector4 CutInverts;

		public int CutCount;

		public bool LimbHit;

		public bool Culled;

		public bool Known;

		public long Layout;

		public int LayoutCount;

		public EnemyAlert Seen;

		public float WakeUntil;

		public float NextScan;
	}

	private struct ClaimLook
	{
		public OutlineColor Color;

		public bool XRay;
	}

	private const int MaxDraws = 128;

	private const int CameraRecheckFrames = 30;

	private const int CollectsPerFrame = 4;

	private const int MaxCuts = 4;

	private const int PassFill = 0;

	private const int PassComposite = 1;

	private const int PassFillXRay = 2;

	private const int PassSilhouette = 3;

	private static readonly ScopeSwitches<EnemyOutline> Scopes = new ScopeSwitches<EnemyOutline>();

	private static readonly EnemyOutlineTracker Tracker = new EnemyOutlineTracker();

	private static readonly OutlineClaims Claims = new OutlineClaims();

	private static Body[] _tracked = new Body[64];

	private static Body[] _claimed = new Body[16];

	private static ClaimLook[] _looks = new ClaimLook[16];

	private static int _version = -1;

	private static int _cameraWait;

	private static int _pictureHeight;

	private static int _settleFrames;

	private static bool _failed;

	private static bool _dirty;

	private static bool _warmTried;

	private static bool _patched;

	private static bool _shown;

	private static float _lineWidth;

	private static System.IntPtr _hud;

	private static CommandBuffer? _buffer;

	private static Material? _material;

	private static RenderTexture? _mask;

	private static Camera? _camera;

	private static Transform? _cameraTransform;

	private static readonly int ColorId = Shader.PropertyToID("_ForgeOutlineColor");

	private static readonly int ParamsId = Shader.PropertyToID("_ForgeOutlineParams");

	private static readonly int CutMtxId = Shader.PropertyToID("_EllipsoidMtx");

	private static readonly int CutInvertsId = Shader.PropertyToID("_EllipsoidInverts");

	private static readonly int CutCountId = Shader.PropertyToID("_EllipsoidCount");

	internal static void Used()
	{
		if (!_patched)
		{
			_patched = true;
			Frame.OnHudComposite("HawChow.NativeSpectator.Core", LayOverStep);
			GameHooks.EnemyLimbDestroyed.After(delegate(Dam_EnemyDamageLimb limb, bool _)
			{
				OutlineLimbPatch.Destroyed(limb);
			});
			GameHooks.EnemyCustomLimbDestroyed.After(delegate(Dam_EnemyDamageLimb_Custom limb, bool _)
			{
				OutlineLimbPatch.Destroyed(limb);
			});
		}
	}

	internal static OutlineHandle Claim(GameObject target, OutlineColor color, int priority, float seconds, bool xRay)
	{
		Used();
		EnemyAgent component = target.GetComponent<EnemyAgent>();
		System.IntPtr pointer = ((component != null) ? component.Pointer : target.Pointer);
		int num = Claims.Add(pointer.ToInt64(), priority, OutlineRules.Until(Time.time, seconds));
		if (_claimed.Length < Claims.Capacity)
		{
			System.Array.Resize(ref _claimed, System.Math.Max(Claims.Capacity, _claimed.Length * 2));
			System.Array.Resize(ref _looks, _claimed.Length);
		}
		float time = Time.time;
		_claimed[num] = new Body
		{
			Pointer = pointer,
			Root = target,
			Agent = component,
			Transform = target.transform,
			WakeUntil = time + 6f,
			NextScan = time + 0.25f
		};
		Collect(ref _claimed[num]);
		_looks[num] = new ClaimLook
		{
			Color = color,
			XRay = xRay
		};
		_dirty = true;
		return new OutlineHandle(num, Claims.Generation(num));
	}

	internal static bool Holds(OutlineHandle handle)
	{
		if (Claims.Live(handle.Slot))
		{
			return Claims.Generation(handle.Slot) == handle.Generation;
		}
		return false;
	}

	internal static void Release(OutlineHandle handle)
	{
		if (Claims.Remove(handle.Slot, handle.Generation))
		{
			_claimed[handle.Slot] = default(Body);
			Blank();
		}
	}

	internal static bool IsOn(EnemyOutline outline)
	{
		return Scopes.IsOn(outline);
	}

	internal static void SetActive(EnemyOutline outline, bool on)
	{
		if (Scopes.Set(outline, on))
		{
			_dirty = true;
		}
	}

	internal static void StyleChanged(EnemyOutline outline)
	{
		if (Scopes.Current == outline)
		{
			_dirty = true;
		}
	}

	internal static void Clear()
	{
		Claims.Clear();
		System.Array.Clear(_claimed, 0, _claimed.Length);
		Stop();
	}

	internal static void LimbDestroyed(EnemyAgent? agent)
	{
		if (agent == null)
		{
			return;
		}
		System.IntPtr pointer = agent.Pointer;
		bool flag = false;
		for (int i = 0; i < Tracker.Capacity; i++)
		{
			if (Tracker.Used(i) && !(_tracked[i].Pointer != pointer))
			{
				_tracked[i].LimbHit = true;
				if (_tracked[i].Renderers != null)
				{
					Collect(ref _tracked[i]);
				}
				flag = true;
			}
		}
		for (int j = 0; j < Claims.Capacity; j++)
		{
			if (Claims.Live(j) && !(_claimed[j].Agent == null) && !(_claimed[j].Agent.Pointer != pointer))
			{
				_claimed[j].LimbHit = true;
				Collect(ref _claimed[j]);
				flag = true;
			}
		}
		if (flag)
		{
			_settleFrames = 45;
			_dirty = true;
		}
	}

	private static void SettleEnded()
	{
		for (int i = 0; i < Tracker.Capacity; i++)
		{
			if (Tracker.Used(i) && _tracked[i].LimbHit)
			{
				_tracked[i].LimbHit = false;
				_tracked[i].Renderers = null;
				_tracked[i].Submeshes = null;
			}
		}
		for (int j = 0; j < Claims.Capacity; j++)
		{
			if (Claims.Live(j) && _claimed[j].LimbHit)
			{
				_claimed[j].LimbHit = false;
				Collect(ref _claimed[j]);
			}
		}
	}

	private static void Drop(int slot)
	{
		_tracked[slot] = default(Body);
		if (Tracker.Release(slot))
		{
			Stop();
		}
	}

	private static void Reconcile(System.ReadOnlySpan<EnemyAgent?> live)
	{
		for (int i = 0; i < Tracker.Capacity; i++)
		{
			if (!Tracker.Used(i))
			{
				continue;
			}
			if (i < live.Length)
			{
				EnemyAgent enemyAgent = live[i];
				if ((object)enemyAgent != null && !(enemyAgent.Pointer != _tracked[i].Pointer))
				{
					continue;
				}
			}
			Drop(i);
		}
	}

	private static void Stop()
	{
		Blank();
		Tracker.ClearSelection();
	}

	private static void Blank()
	{
		_shown = false;
		_buffer?.Clear();
		_dirty = true;
	}

	private static void ExpireClaims()
	{
		if (Claims.Count == 0)
		{
			return;
		}
		if (Claims.Expire(Frame.GameTime))
		{
			Stop();
		}
		for (int i = 0; i < Claims.Capacity; i++)
		{
			if (Claims.Live(i))
			{
				ref Body reference = ref _claimed[i];
				if (NativeObjects.Gone(reference.Root) || NativeObjects.Gone(reference.Transform))
				{
					Claims.Remove(i, Claims.Generation(i));
					reference = default(Body);
					Stop();
				}
			}
		}
	}

	internal static void Tick()
	{
		WarmUp();
		ExpireClaims();
		EnemyOutline current = Scopes.Current;
		if (Off())
		{
			if (_shown)
			{
				Stop();
			}
		}
		else
		{
			if (!EnsureCamera())
			{
				return;
			}
			PictureSize(_camera);
			if (_settleFrames > 0)
			{
				_dirty = true;
				if (--_settleFrames == 0)
				{
					SettleEnded();
				}
			}
			WatchCulling();
			RescanClaims(Frame.GameTime);
			if (current == null)
			{
				if (Tracker.SelectedCount > 0)
				{
					Tracker.ClearSelection();
					_dirty = true;
				}
				if (_dirty)
				{
					Rebuild(null);
				}
				return;
			}
			System.ReadOnlySpan<EnemyAgent> live = ForgeCore.Enemies.Live;
			float gameTime = Frame.GameTime;
			if (_tracked.Length < live.Length)
			{
				System.Array.Resize(ref _tracked, System.Math.Max(live.Length, _tracked.Length * 2));
			}
			if (ForgeCore.Enemies.Version != _version)
			{
				_version = ForgeCore.Enemies.Version;
				Reconcile(live);
			}
			int num = 0;
			int num2 = 0;
			while (num < 24 && num2 < live.Length)
			{
				int num3 = Tracker.NextSlot(live.Length);
				EnemyAgent enemyAgent = live[num3];
				if ((object)enemyAgent != null)
				{
					num++;
					ref Body reference = ref _tracked[num3];
					if (reference.Pointer != enemyAgent.Pointer)
					{
						reference = new Body
						{
							Pointer = enemyAgent.Pointer,
							Root = enemyAgent.gameObject,
							Agent = enemyAgent,
							Transform = enemyAgent.transform,
							AI = enemyAgent.AI,
							Locomotion = enemyAgent.Locomotion
						};
					}
					if (NativeObjects.Gone(enemyAgent) || NativeObjects.Gone(reference.Transform))
					{
						Drop(num3);
					}
					else
					{
						EnemyAlert enemyAlert = ForgeCore.Enemies.Alert(enemyAgent.Alive, reference.AI, reference.Locomotion);
						if (!reference.Known || reference.Seen != enemyAlert)
						{
							reference.Known = true;
							reference.Seen = enemyAlert;
							reference.WakeUntil = gameTime + 6f;
							reference.NextScan = gameTime + 0.25f;
						}
						Vector3 vector = BodyPosition(ref reference);
						Tracker.Set(num3, ForgeCore.Enemies.Generation(num3), vector.x, vector.y, vector.z, enemyAlert);
					}
				}
				num2++;
			}
			int i = 0;
			int num4 = 0;
			for (; i < Tracker.SelectedCount; i++)
			{
				if (num4 >= 4)
				{
					break;
				}
				ref Body reference2 = ref _tracked[Tracker.SelectedSlot(i)];
				if (reference2.Renderers != null && OutlineRules.WakeScanDue(gameTime, reference2.WakeUntil, reference2.NextScan))
				{
					reference2.NextScan = gameTime + 0.25f;
					if (Rescan(ref reference2))
					{
						_dirty = true;
					}
					num4++;
				}
			}
			Vector3 vector2 = EngineCalls.Position(_cameraTransform);
			Quaternion quaternion = EngineCalls.Rotation(_cameraTransform);
			float fx = 2f * (quaternion.x * quaternion.z + quaternion.w * quaternion.y);
			float fy = 2f * (quaternion.y * quaternion.z - quaternion.w * quaternion.x);
			float fz = 1f - 2f * (quaternion.x * quaternion.x + quaternion.y * quaternion.y);
			EnemyOutlineStyle style = current.Style;
			if (Tracker.Select(style, vector2.x, vector2.y, vector2.z, fx, fy, fz) || _dirty)
			{
				Rebuild(style);
			}
		}
	}

	private static Vector3 BodyPosition(ref Body body)
	{
		Renderer[] renderers = body.Renderers;
		if (renderers != null)
		{
			foreach (Renderer renderer in renderers)
			{
				if (!NativeObjects.Gone(renderer) && Models.Drawn(renderer) && EngineCalls.Bounds(renderer, out var center, out var _))
				{
					return center;
				}
			}
		}
		return EngineCalls.Position(body.Transform);
	}

	private static void WatchCulling()
	{
		for (int i = 0; i < Claims.Capacity; i++)
		{
			if (Claims.Live(i))
			{
				Watch(ref _claimed[i]);
			}
		}
		for (int j = 0; j < Tracker.SelectedCount; j++)
		{
			Watch(ref _tracked[Tracker.SelectedSlot(j)]);
		}
	}

	private static void Watch(ref Body body)
	{
		bool flag = IsCulled(ref body);
		if (flag != body.Culled)
		{
			body.Culled = flag;
			if (!flag && body.Renderers != null)
			{
				Collect(ref body);
			}
			_dirty = true;
		}
	}

	private static void RescanClaims(float now)
	{
		int i = 0;
		int num = 0;
		for (; i < Claims.Capacity; i++)
		{
			if (num >= 4)
			{
				break;
			}
			if (!Claims.Live(i))
			{
				continue;
			}
			ref Body reference = ref _claimed[i];
			if (reference.Renderers != null && !(now < reference.NextScan) && (!(now >= reference.WakeUntil) || reference.Renderers.Length == 0))
			{
				reference.NextScan = now + 0.25f;
				if (Rescan(ref reference))
				{
					_dirty = true;
				}
				num++;
			}
		}
	}

	private static bool Rescan(ref Body body)
	{
		Il2CppArrayBase<Renderer> componentsInChildren = body.Root.GetComponentsInChildren<Renderer>(includeInactive: false);
		if (componentsInChildren.Length == body.LayoutCount && Signature(componentsInChildren) == body.Layout)
		{
			return false;
		}
		Collect(ref body, componentsInChildren);
		return true;
	}

	private static long Signature(Il2CppArrayBase<Renderer> all)
	{
		long num = -3750763034362895579L;
		for (int i = 0; i < all.Length; i++)
		{
			Renderer renderer = all[i];
			long num2 = renderer.Pointer.ToInt64() * 4 + (Models.Drawn(renderer) ? 1 : 0) + ((renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly) ? 2 : 0);
			num = (num ^ num2) * 1099511628211L;
		}
		return num;
	}

	private static bool IsCulled(ref Body body)
	{
		if (NativeObjects.Gone(body.Agent))
		{
			return false;
		}
		ref C_MovingCuller culler = ref body.Culler;
		C_MovingCuller c_MovingCuller = culler ?? (culler = body.Agent.MovingCuller);
		if (c_MovingCuller != null)
		{
			return !c_MovingCuller.IsShown;
		}
		return false;
	}

	private static bool Off()
	{
		if (!_failed && (Scopes.Current != null || Claims.Count != 0) && Plugin.Outlines.Value)
		{
			return HudFocus.Away;
		}
		return true;
	}

	private static void LayOverStep(UI_Apply hud, RenderTexture frame)
	{
		try
		{
			LayOver(hud.Pointer, frame);
		}
		catch (System.Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-outline-could-not-be-laid-over", "The outline could not be laid over the frame: " + ex);
		}
	}

	private static void LayOver(System.IntPtr hud, RenderTexture frame)
	{
		if (_shown && !(hud != _hud) && !NativeObjects.Gone(_mask))
		{
			RenderTexture active = RenderTexture.active;
			Shader.SetGlobalVector(ParamsId, new Vector4(_lineWidth, 0f, 0f, 0f));
			Graphics.Blit(_mask, frame, _material, 1);
			RenderTexture.active = active;
		}
	}

	private static bool EnsureCamera()
	{
		if (!NativeObjects.Gone(_camera) && !NativeObjects.Gone(_cameraTransform))
		{
			return true;
		}
		if ((object)_camera != null)
		{
			_camera = null;
			_cameraTransform = null;
			Tracker.ClearSelection();
		}
		if (_cameraWait-- > 0)
		{
			return false;
		}
		_cameraWait = 30;
		ClusteredRendering current = ClusteredRendering.Current;
		Camera camera = ((current == null) ? null : current.m_camera);
		if (camera == null)
		{
			return false;
		}
		if (_material == null && !Prepare())
		{
			return false;
		}
		UI_Apply component = camera.GetComponent<UI_Apply>();
		if (component == null)
		{
			_failed = true;
			Plugin.Logger.ErrorOnce("visual-outlines-are-off-games-camera", "Outlines are off: the game's camera has no UI_Apply to lay the line under its HUD.");
			return false;
		}
		_hud = component.Pointer;
		camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, _buffer);
		_camera = camera;
		_cameraTransform = camera.transform;
		_dirty = true;
		return true;
	}

	private static void WarmUp()
	{
		if (_material != null || _failed || _warmTried || !_patched || !Plugin.Outlines.Value || !GameEventSources.Landed)
		{
			return;
		}
		_warmTried = true;
		LandingWork.Add("HawChow.NativeSpectator.Core", "outline-build", delegate
		{
			if (!_failed && (_material != null || Prepare()))
			{
				Mask(Screen.width, Screen.height);
			}
		});
		LandingWork.Add("HawChow.NativeSpectator.Core", "outline-draw", delegate
		{
			if (!_failed && _material != null && !NativeObjects.Gone(_mask))
			{
				DrawOnce();
			}
		});
	}

	private static void DrawOnce()
	{
		RenderTexture temporary = RenderTexture.GetTemporary(16, 16, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
		try
		{
			Graphics.Blit(Texture2D.blackTexture, temporary, _material, 0);
			Graphics.Blit(Texture2D.blackTexture, temporary, _material, 2);
			Graphics.Blit(Texture2D.blackTexture, temporary, _material, 3);
			Graphics.Blit(_mask, temporary, _material, 1);
		}
		catch (System.Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-outline-passes-could-not-be-drawn", "Outline passes could not be drawn ahead of use (the first outlined frame pays for it): " + ex);
		}
		finally
		{
			RenderTexture.ReleaseTemporary(temporary);
		}
	}

	private static bool Prepare()
	{
		try
		{
			if (!EngineCalls.Prepare(out string why))
			{
				throw new System.InvalidOperationException("an engine call is missing (" + why + ")");
			}
			if (!EngineCalls.HasBounds)
			{
				Plugin.Logger.ErrorOnce("visual-renderer-bounds-call-missing-so-outline", "The renderer bounds call is missing, so an outline follows the enemy's agent instead of its drawn body during wake-up and climb-out animations.");
			}
			_material = new Material(Shaders.Outline ?? throw new System.InvalidOperationException("the outline shader is not loaded"))
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			_buffer = new CommandBuffer
			{
				name = "ForgeVisual outline"
			};
			Camera.onPreRender = ((Camera.onPreRender == null) ? ((Camera.CameraCallback)(System.Action<Camera>)BeforeRender) : Il2CppSystem.Delegate.Combine(Camera.onPreRender, (Camera.CameraCallback)(System.Action<Camera>)BeforeRender).Cast<Camera.CameraCallback>());
			return true;
		}
		catch (System.Exception ex)
		{
			_failed = true;
			Plugin.Logger.ErrorOnce("visual-outlines-are-off", "Outlines are off: " + ex?.ToString() + ".");
			return false;
		}
	}

	private static void Rebuild(EnemyOutlineStyle? style)
	{
		_dirty = false;
		CommandBuffer buffer = _buffer;
		buffer.Clear();
		_shown = false;
		if (Tracker.SelectedCount == 0 && Claims.Count == 0)
		{
			return;
		}
		_shown = true;
		RenderTexture renderTexture = Mask();
		buffer.SetRenderTarget(renderTexture, BuiltinRenderTextureType.CurrentActive);
		buffer.ClearRenderTarget(clearDepth: false, clearColor: true, Color.clear);
		float x = (_lineWidth = OutlineRules.PixelWidth(style?.Width ?? 1.6f, _pictureHeight));
		if (Claims.Count > 0)
		{
			buffer.SetGlobalVector(ParamsId, new Vector4(x, 1000000f, 0.001f, 0f));
			for (int i = 0; i < Claims.Capacity; i++)
			{
				if (Claims.Live(i) && Claims.Winner(Claims.Key(i)) == i && (style == null || Claims.Priority(i) >= style.Priority || !AutomaticHolds(_claimed[i].Pointer)))
				{
					Draw(buffer, ref _claimed[i], _looks[i].Color, _looks[i].XRay ? 2 : 0);
				}
			}
		}
		if (style != null && Tracker.SelectedCount > 0)
		{
			buffer.SetGlobalVector(ParamsId, new Vector4(x, style.Range, System.Math.Max(style.FadeDistance, 0.001f), 0f));
			int num = 0;
			for (int j = 0; j < Tracker.SelectedCount; j++)
			{
				ref Body reference = ref _tracked[Tracker.SelectedSlot(j)];
				if (Claims.Count > 0 && Claims.Overrides(reference.Pointer.ToInt64(), style.Priority))
				{
					continue;
				}
				if (reference.Renderers == null)
				{
					if (num == 4)
					{
						_dirty = true;
						continue;
					}
					num++;
					Collect(ref reference);
				}
				Draw(buffer, ref reference, style.ColorOf(Tracker.SelectedState(j)), style.XRay ? 2 : 0);
			}
		}
		buffer.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
	}

	private static bool AutomaticHolds(System.IntPtr pointer)
	{
		for (int i = 0; i < Tracker.SelectedCount; i++)
		{
			if (_tracked[Tracker.SelectedSlot(i)].Pointer == pointer)
			{
				return true;
			}
		}
		return false;
	}

	private static void Draw(CommandBuffer buffer, ref Body body, OutlineColor color, int pass)
	{
		body.Culled = IsCulled(ref body);
		if (body.Culled)
		{
			return;
		}
		buffer.SetGlobalVector(ColorId, new Vector4(Mathf.GammaToLinearSpace(color.R), Mathf.GammaToLinearSpace(color.G), Mathf.GammaToLinearSpace(color.B), color.A));
		if (body.CutCount > 0)
		{
			buffer.SetGlobalMatrixArray(CutMtxId, body.CutMtx);
			buffer.SetGlobalVector(CutInvertsId, body.CutInverts);
		}
		Renderer[] renderers = body.Renderers;
		if (renderers == null)
		{
			return;
		}
		int num = -1;
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer renderer = renderers[i];
			if (NativeObjects.Gone(renderer) || !Models.Drawn(renderer) || !body.Objects[i].activeInHierarchy)
			{
				continue;
			}
			int num2 = (body.Cut[i] ? body.CutCount : 0);
			if (num2 != num)
			{
				num = num2;
				buffer.SetGlobalFloat(CutCountId, num2);
			}
			for (int j = 0; j < body.Submeshes[i]; j++)
			{
				if (pass == 0)
				{
					buffer.DrawRenderer(renderer, _material, j, 3);
				}
				buffer.DrawRenderer(renderer, _material, j, pass);
			}
		}
	}

	private static void BeforeRender(Camera camera)
	{
		if (!(camera != _camera) && !Off())
		{
			PictureSize(camera);
			if (_dirty)
			{
				Rebuild(Scopes.Current?.Style);
			}
		}
	}

	private static void PictureSize(Camera camera)
	{
		int num = EngineCalls.PixelHeight(camera);
		if (num != _pictureHeight)
		{
			_pictureHeight = num;
			_dirty = true;
		}
	}

	private static RenderTexture Mask()
	{
		return Mask(_camera.pixelWidth, _camera.pixelHeight);
	}

	private static RenderTexture Mask(int width, int height)
	{
		if (!NativeObjects.Gone(_mask) && _mask.width == width && _mask.height == height)
		{
			return _mask;
		}
		if (!NativeObjects.Gone(_mask))
		{
			_mask.Release();
			UnityEngine.Object.Destroy(_mask);
		}
		_mask = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
		{
			name = "ForgeVisual outline mask",
			hideFlags = HideFlags.HideAndDontSave,
			filterMode = FilterMode.Point
		};
		_mask.Create();
		return _mask;
	}

	private static void Collect(ref Body body)
	{
		Collect(ref body, body.Root.GetComponentsInChildren<Renderer>(includeInactive: false));
	}

	private static void Collect(ref Body body, Il2CppArrayBase<Renderer> all)
	{
		body.Layout = Signature(all);
		body.LayoutCount = all.Length;
		List<Renderer> list = new List<Renderer>();
		foreach (Renderer item in all)
		{
			if ((item.TryCast<SkinnedMeshRenderer>() != null || item.TryCast<MeshRenderer>() != null) && item.shadowCastingMode != ShadowCastingMode.ShadowsOnly && Solid(item))
			{
				list.Add(item);
			}
		}
		float[] array = new float[list.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = 0f - list[i].bounds.size.sqrMagnitude;
		}
		Renderer[] array2 = list.ToArray();
		System.Array.Sort(array, array2);
		List<Renderer> list2 = new List<Renderer>();
		OutlineDrawSet.Collect(array2, (Renderer r) => !NativeObjects.Gone(r) && Models.Drawn(r) && r.sharedMaterials.Length > 0, (Renderer r) => r.sharedMaterials.Length, 128, list2);
		int[] array3 = new int[list2.Count];
		GameObject[] array4 = new GameObject[list2.Count];
		for (int j = 0; j < array3.Length; j++)
		{
			array3[j] = list2[j].sharedMaterials.Length;
			array4[j] = list2[j].gameObject;
		}
		body.Renderers = list2.ToArray();
		body.Submeshes = array3;
		body.Objects = array4;
		ReadCuts(ref body);
	}

	private static bool Solid(Renderer renderer)
	{
		foreach (Material sharedMaterial in renderer.sharedMaterials)
		{
			if (sharedMaterial != null && sharedMaterial.renderQueue <= 2500)
			{
				return true;
			}
		}
		return false;
	}

	private static void ReadCuts(ref Body body)
	{
		body.CutCount = 0;
		body.CutMtx = null;
		Renderer[] renderers = body.Renderers;
		body.Cut = new bool[renderers.Length];
		if (body.Agent == null)
		{
			return;
		}
		CD_CharacterDestruction componentInChildren = body.Agent.GetComponentInChildren<CD_CharacterDestruction>();
		MaterialPropertyBlock materialPropertyBlock = ((componentInChildren == null) ? null : componentInChildren.m_propertyBlock);
		Il2CppReferenceArray<Renderer> il2CppReferenceArray = ((componentInChildren == null) ? null : componentInChildren.m_renderers);
		if (materialPropertyBlock == null || il2CppReferenceArray == null)
		{
			return;
		}
		for (int i = 0; i < renderers.Length; i++)
		{
			for (int j = 0; j < il2CppReferenceArray.Length; j++)
			{
				if (il2CppReferenceArray[j] != null && il2CppReferenceArray[j].Pointer == renderers[i].Pointer)
				{
					body.Cut[i] = true;
					break;
				}
			}
		}
		int num = System.Math.Min((int)materialPropertyBlock.GetFloat(CutCountId), 4);
		Il2CppStructArray<Matrix4x4> il2CppStructArray = ((num > 0) ? materialPropertyBlock.GetMatrixArray(CutMtxId) : null);
		if (il2CppStructArray != null && il2CppStructArray.Length >= num)
		{
			Matrix4x4[] array = new Matrix4x4[4];
			for (int k = 0; k < num; k++)
			{
				array[k] = il2CppStructArray[k];
			}
			body.CutMtx = array;
			body.CutInverts = materialPropertyBlock.GetVector(CutInvertsId);
			body.CutCount = num;
		}
	}
}
