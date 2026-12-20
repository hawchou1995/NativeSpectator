using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppSystem;
using UnityEngine;

namespace ForgeCore;

public static class Frame
{
	internal static class HudComposite
	{
		private sealed class Entry : System.IDisposable
		{
			internal readonly string ModId;

			internal System.Action<UI_Apply, RenderTexture>? Step;

			internal UI_Apply? Original;

			internal UI_Apply? StandIn;

			internal System.Func<RenderTexture?>? Frame;

			internal bool Ended;

			internal bool Reported;

			internal Entry(string modId)
			{
				ModId = modId;
			}

			public void Dispose()
			{
				Ended = true;
			}
		}

		private static readonly List<Entry> Steps = new List<Entry>();

		private static readonly List<Entry> StandIns = new List<Entry>();

		private static bool _patched;

		internal static System.IDisposable AddStep(string modId, System.Action<UI_Apply, RenderTexture> step)
		{
			if (step == null)
			{
				throw new System.ArgumentNullException("step");
			}
			return Add(Steps, new Entry(Named(modId))
			{
				Step = step
			});
		}

		internal static System.IDisposable AddStandIn(string modId, UI_Apply original, UI_Apply standIn, System.Func<RenderTexture?> frame)
		{
			if (original == null)
			{
				throw new System.ArgumentNullException("original");
			}
			if (standIn == null)
			{
				throw new System.ArgumentNullException("standIn");
			}
			if (frame == null)
			{
				throw new System.ArgumentNullException("frame");
			}
			return Add(StandIns, new Entry(Named(modId))
			{
				Original = original,
				StandIn = standIn,
				Frame = frame
			});
		}

		private static string Named(string modId)
		{
			if (!string.IsNullOrWhiteSpace(modId))
			{
				return modId;
			}
			throw new System.ArgumentException("Name the mod (its plugin GUID).", "modId");
		}

		private static System.IDisposable Add(List<Entry> list, Entry entry)
		{
			list.RemoveAll((Entry ended) => ended.Ended);
			list.Add(entry);
			if (!_patched)
			{
				_patched = true;
				Patches.Lazy("HawChow.NativeSpectator.Core", delegate(Harmony harmony)
				{
					harmony.PatchAll(typeof(HudCompositePatch));
				}).Ensure();
			}
			return entry;
		}

		internal static void Run(UI_Apply hud, ref RenderTexture frame)
		{
			System.IntPtr pointer = hud.Pointer;
			for (int i = 0; i < StandIns.Count; i++)
			{
				Entry entry = StandIns[i];
				if (entry.Ended || entry.StandIn.Pointer != pointer)
				{
					continue;
				}
				hud = entry.Original;
				try
				{
					RenderTexture renderTexture = entry.Frame();
					if (renderTexture != null)
					{
						frame = renderTexture;
					}
				}
				catch (System.Exception error)
				{
					Report(entry, error);
				}
				break;
			}
			for (int j = 0; j < Steps.Count; j++)
			{
				Entry entry2 = Steps[j];
				if (!entry2.Ended)
				{
					try
					{
						entry2.Step(hud, frame);
					}
					catch (System.Exception error2)
					{
						Report(entry2, error2);
					}
				}
			}
		}

		private static void Report(Entry entry, System.Exception error)
		{
			if (!entry.Reported)
			{
				entry.Reported = true;
				Log.For(entry.ModId).ErrorOnce("core-callback-failed", entry.ModId + " HUD composite " + ((entry.Step != null) ? "step" : "stand-in") + " failed: " + error);
			}
		}
	}

	[HarmonyPatch(typeof(UI_Apply), "OnRenderImage")]
	private static class HudCompositePatch
	{
		private static readonly int MaterialField = NativeObjects.FieldOffset<UI_Apply>("m_UIBlitterMaterial_Instance");

		private static readonly int NativeField = NativeObjects.FieldOffset<UnityEngine.Object>("m_CachedPtr");

		private static bool _reported;

		private static bool Prefix(UI_Apply __instance, ref RenderTexture src, RenderTexture dest)
		{
			HudComposite.Run(__instance, ref src);
			System.IntPtr intPtr = Marshal.ReadIntPtr(__instance.Pointer, MaterialField);
			if (intPtr != System.IntPtr.Zero && Marshal.ReadIntPtr(intPtr, NativeField) != System.IntPtr.Zero)
			{
				return true;
			}
			Graphics.Blit(src, dest);
			if (_reported)
			{
				return false;
			}
			_reported = true;
			Plugin.Logger.ErrorOnce("core-hud-compositor-without-material", "The game's HUD compositor on " + __instance.name + " has no material (" + ((intPtr == System.IntPtr.Zero) ? "none set" : "destroyed") + "): its frames are shown without the HUD. Reported once.");
			return false;
		}
	}

	private static class PreCull
	{
		private sealed class Entry : System.IDisposable
		{
			internal readonly string ModId;

			internal readonly System.Action<Camera> Callback;

			internal bool Ended;

			internal bool Reported;

			internal Entry(string modId, System.Action<Camera> callback)
			{
				ModId = modId;
				Callback = callback;
			}

			public void Dispose()
			{
				if (!Ended)
				{
					Ended = true;
					Prune();
				}
			}
		}

		private static readonly List<Entry> Entries = new List<Entry>();

		private static Camera.CameraCallback? _native;

		private static bool _running;

		internal static System.IDisposable Add(string modId, System.Action<Camera> callback)
		{
			if (string.IsNullOrWhiteSpace(modId))
			{
				throw new System.ArgumentException("Name the mod (its plugin GUID).", "modId");
			}
			if (callback == null)
			{
				throw new System.ArgumentNullException("callback");
			}
			Entry entry = new Entry(modId, callback);
			Entries.Add(entry);
			if (_native == null)
			{
				_native = DelegateSupport.ConvertDelegate<Camera.CameraCallback>(new System.Action<Camera>(Run));
				Camera.onPreCull = ((Camera.onPreCull == null) ? _native : Il2CppSystem.Delegate.Combine(Camera.onPreCull, _native).Cast<Camera.CameraCallback>());
			}
			return entry;
		}

		private static void Run(Camera camera)
		{
			_running = true;
			int count = Entries.Count;
			for (int i = 0; i < count; i++)
			{
				Entry entry = Entries[i];
				if (entry.Ended)
				{
					continue;
				}
				try
				{
					entry.Callback(camera);
				}
				catch (System.Exception ex)
				{
					if (!entry.Reported)
					{
						entry.Reported = true;
						Log.For(entry.ModId).ErrorOnce("core-callback-failed", entry.ModId + " pre-cull callback failed: " + ex);
					}
				}
			}
			_running = false;
			Prune();
		}

		private static void Prune()
		{
			if (!_running)
			{
				Entries.RemoveAll((Entry entry) => entry.Ended);
				if (Entries.Count == 0 && !(_native == null))
				{
					Camera.onPreCull = Il2CppSystem.Delegate.Remove(Camera.onPreCull, _native)?.Cast<Camera.CameraCallback>();
					_native = null;
				}
			}
		}
	}

	internal static readonly FrameBook Updates = new FrameBook("update");

	internal static readonly FrameBook LateUpdates = new FrameBook("late update");

	internal static readonly FrameBook FixedUpdates = new FrameBook("fixed update");

	internal static readonly FrameBook Quits = new FrameBook("quit");

	private static eFocusState _focus;

	private static int _focusFrame = -1;

	private static bool _focusFailed;

	public static float UnscaledTime { get; private set; }

	public static float UnscaledDeltaTime { get; private set; }

	public static float GameTime { get; private set; }

	public static float DeltaTime { get; private set; }

	public static int ScreenWidth { get; private set; }

	public static int ScreenHeight { get; private set; }

	public static int Count { get; private set; }

	public static eFocusState Focus
	{
		get
		{
			int frameCount = Time.frameCount;
			if (frameCount == _focusFrame)
			{
				return _focus;
			}
			_focusFrame = frameCount;
			try
			{
				_focus = FocusStateManager.CurrentState;
			}
			catch (System.Exception ex)
			{
				if (!_focusFailed)
				{
					_focusFailed = true;
					Plugin.Logger.ErrorOnce("core-reading-focus-state-failed", "Reading the game's focus state failed: " + ex);
				}
			}
			return _focus;
		}
	}

	internal static void Stamp()
	{
		UnscaledTime = Time.unscaledTime;
		UnscaledDeltaTime = Time.unscaledDeltaTime;
		GameTime = Time.time;
		DeltaTime = Time.deltaTime;
		ScreenWidth = Screen.width;
		ScreenHeight = Screen.height;
		Count = Time.frameCount;
	}

	public static void OnFixedUpdate(string modId, System.Action callback)
	{
		FixedUpdates.Add(modId, callback);
	}

	public static void OnUpdate(string modId, System.Action callback)
	{
		Updates.Add(modId, callback);
	}

	public static void OnLateUpdate(string modId, System.Action callback)
	{
		LateUpdates.Add(modId, callback);
	}

	public static void OnQuit(string modId, System.Action callback)
	{
		Quits.Add(modId, callback);
	}

	public static System.IDisposable OnPreCull(string modId, System.Action<Camera> callback)
	{
		return PreCull.Add(modId, callback);
	}

	public static System.IDisposable OnHudComposite(string modId, System.Action<UI_Apply, RenderTexture> step)
	{
		return HudComposite.AddStep(modId, step);
	}

	public static System.IDisposable StandInForHud(string modId, UI_Apply original, UI_Apply standIn, System.Func<RenderTexture?> frame)
	{
		return HudComposite.AddStandIn(modId, original, standIn, frame);
	}
}
