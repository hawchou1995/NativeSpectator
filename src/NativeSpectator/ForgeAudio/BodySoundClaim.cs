using System;
using ForgeCore;
using UnityEngine;

namespace ForgeAudio;

public sealed class BodySoundClaim : IDisposable
{
	internal readonly Func<BodySound, Vector3, bool> Handler;

	internal readonly Transform RootTransform;

	internal ClaimBook<BodySoundClaim>.Entry? Entry;

	internal bool HandlerFailed;

	public string ModId { get; }

	public GameObject Root { get; }

	public BodySound Kinds { get; }

	public int Priority { get; }

	public bool Active => Entry?.Live ?? false;

	internal BodySoundClaim(string modId, GameObject root, BodySound kinds, int priority, Func<BodySound, Vector3, bool> handler)
	{
		ModId = modId;
		Root = root;
		Kinds = kinds;
		Priority = priority;
		Handler = handler;
		RootTransform = root.transform;
	}

	public void Refresh()
	{
		if (Active)
		{
			if (NativeObjects.Gone(Root))
			{
				Dispose();
			}
			else
			{
				BodySounds.Book.Reset(Entry, BodySounds.Collect(Root));
			}
		}
	}

	public void Dispose()
	{
		if (Entry != null)
		{
			BodySounds.Book.Remove(Entry);
		}
	}
}
