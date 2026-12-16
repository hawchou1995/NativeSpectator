using System;
using System.Runtime.InteropServices;
using Feedback;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeAudio;

internal static class BodySounds
{
	internal static readonly ClaimBook<BodySoundClaim> Book = new ClaimBook<BodySoundClaim>();

	private const BodySound AllKinds = BodySound.Footstep | BodySound.Movement;

	private static int _rootOffset = -1;

	internal static BodySoundClaim? Claim(string modId, GameObject root, BodySound kinds, Func<BodySound, Vector3, bool> handler, int priority)
	{
		string text = null;
		if (!AudioKit.ValidIdentity(modId))
		{
			text = "invalid mod ID";
		}
		else if (root == null || root.WasCollected)
		{
			text = "no root";
		}
		else if (kinds == (BodySound)0 || ((uint)kinds & 0xFFFFFFFCu) != 0)
		{
			int num = (int)kinds;
			text = "invalid kinds " + num;
		}
		else if (handler == null)
		{
			text = "no handler";
		}
		if (text != null)
		{
			AudioLog.Report(AudioError.InvalidOptions, (modId ?? "?") + ": body sound claim refused (" + text + ").");
			return null;
		}
		if (!AudioKit.OnMainThread)
		{
			AudioLog.Report(AudioError.WrongThread, modId + ": body sounds must be claimed on the Unity main thread.");
			return null;
		}
		if (!Ready())
		{
			return null;
		}
		Plugin.InstallHooks(HookGroup.Body);
		if (!Ready())
		{
			return null;
		}
		BodySoundClaim bodySoundClaim = new BodySoundClaim(modId, root, kinds, priority, handler);
		IntPtr[] pointers = Collect(root);
		bodySoundClaim.Entry = Book.Add(bodySoundClaim, pointers, (int)kinds, priority);
		return bodySoundClaim;
	}

	internal static IntPtr[] Collect(GameObject root)
	{
		Il2CppArrayBase<Transform> componentsInChildren = root.GetComponentsInChildren<Transform>(includeInactive: true);
		IntPtr[] array = new IntPtr[componentsInChildren.Length];
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			array[i] = componentsInChildren[i].Pointer;
		}
		return array;
	}

	internal static void Clear()
	{
		Book.Clear();
	}

	private static bool Ready()
	{
		if (_rootOffset >= 0)
		{
			return true;
		}
		if (_rootOffset == int.MinValue)
		{
			return false;
		}
		try
		{
			_rootOffset = NativeObjects.FieldOffset<FeedbackPlayer>("m_root");
			return true;
		}
		catch (Exception ex)
		{
			Disable("the feedback player's root cannot be read: " + ex);
			return false;
		}
	}

	internal static void Disable(string reason)
	{
		if (_rootOffset != int.MinValue)
		{
			_rootOffset = int.MinValue;
			AudioLog.Report(AudioError.EnvironmentUnavailable, "Body sounds cannot be replaced (" + reason + "); body sound claims are refused and the game's sounds stay.");
		}
	}

	internal static bool Taken(FeedbackPlayer player, BodySound kind, Vector3 position, bool positioned)
	{
		if (Book.Count == 0 || _rootOffset < 0 || player == null)
		{
			return false;
		}
		BodySoundClaim bodySoundClaim = Book.Find(Marshal.ReadIntPtr(player.Pointer + _rootOffset), (int)kind);
		if (bodySoundClaim == null)
		{
			return false;
		}
		try
		{
			if (!positioned)
			{
				position = bodySoundClaim.RootTransform.position;
			}
			return bodySoundClaim.Handler(kind, position);
		}
		catch (Exception ex)
		{
			if (!bodySoundClaim.HandlerFailed)
			{
				AudioLog.Report(AudioError.CallbackFailed, bodySoundClaim.ModId + ": body sound handler failed; the game's sound plays (" + ex?.ToString() + ").");
			}
			bodySoundClaim.HandlerFailed = true;
			return false;
		}
	}
}
