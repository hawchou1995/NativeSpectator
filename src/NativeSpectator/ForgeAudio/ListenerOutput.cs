using System;
using System.Collections.Generic;
using ForgeCore;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeAudio;

internal static class ListenerOutput
{
	private static AudioListener? _owned;

	private static AudioListener? _selected;

	private static readonly List<AudioListener> Cached = new List<AudioListener>();

	private static bool _scanned;

	private static bool _focused;

	private static IntPtr _camera;

	private static bool _duplicateReported;

	internal static bool Present => Active(_selected);

	private static bool Alive(AudioListener? listener)
	{
		return !NativeObjects.Gone(listener);
	}

	private static bool Active(AudioListener? listener)
	{
		if (Alive(listener))
		{
			return listener.isActiveAndEnabled;
		}
		return false;
	}

	internal static bool Active(Camera? camera)
	{
		if (!NativeObjects.Gone(camera))
		{
			return camera.isActiveAndEnabled;
		}
		return false;
	}

	internal static void Refresh(Camera? camera, bool focused, bool levelChanged)
	{
		IntPtr intPtr = (Active(camera) ? camera.Pointer : IntPtr.Zero);
		bool num = intPtr != _camera || levelChanged;
		if (num)
		{
			ReleaseOwned();
			_camera = intPtr;
		}
		if (num || !_scanned || focused != _focused || ((object)_selected != null && !Active(_selected)))
		{
			Il2CppReferenceArray<UnityEngine.Object> il2CppReferenceArray = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<AudioListener>());
			Cached.Clear();
			for (int i = 0; i < il2CppReferenceArray.Length; i++)
			{
				AudioListener audioListener = il2CppReferenceArray[i]?.TryCast<AudioListener>();
				if ((object)audioListener != null)
				{
					Cached.Add(audioListener);
				}
			}
			_scanned = true;
			_focused = focused;
		}
		AudioListener audioListener2 = null;
		int num2 = 0;
		for (int j = 0; j < Cached.Count; j++)
		{
			AudioListener audioListener3 = Cached[j];
			if (Active(audioListener3) && (!Alive(_owned) || !(audioListener3.Pointer == _owned.Pointer)))
			{
				num2++;
				if (audioListener2 == null || (intPtr != IntPtr.Zero && audioListener3.gameObject.Pointer == camera.gameObject.Pointer))
				{
					audioListener2 = audioListener3;
				}
			}
		}
		bool ownedOnCamera = Alive(_owned) && intPtr != IntPtr.Zero && _owned.gameObject.Pointer == camera.gameObject.Pointer;
		ListenerDecision num3 = ListenerPolicy.Decide(intPtr != IntPtr.Zero, ownedOnCamera, num2);
		if (num3 != ListenerDecision.KeepOwned)
		{
			ReleaseOwned();
		}
		if (num3 == ListenerDecision.CreateOwned)
		{
			_owned = camera.gameObject.AddComponent(Il2CppType.Of<AudioListener>()).Cast<AudioListener>();
		}
		if (Alive(_owned))
		{
			_owned.enabled = true;
		}
		_selected = audioListener2 ?? _owned;
		if (num2 > 1 && !_duplicateReported)
		{
			AudioLog.Report(AudioError.ListenerUnavailable, "Multiple external Unity AudioListeners are active; Kit created none and will not modify foreign components.");
		}
		_duplicateReported = num2 > 1;
	}

	private static void ReleaseOwned()
	{
		if (Alive(_owned))
		{
			_owned.enabled = false;
			UnityEngine.Object.Destroy(_owned);
		}
		_owned = null;
	}

	internal static void Shutdown()
	{
		ReleaseOwned();
		_selected = null;
		Cached.Clear();
		_scanned = false;
		_camera = IntPtr.Zero;
		_duplicateReported = false;
	}
}
