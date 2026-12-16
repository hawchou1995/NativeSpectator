using System;
using System.Collections.Generic;
using Enemies;
using Il2CppSystem.Collections.Generic;
using Player;
using UnityEngine;

namespace ForgeCore;

public static class Recording
{
	private static readonly Observers<IShownObserver> All = new Observers<IShownObserver>();

	private static readonly System.Collections.Generic.Dictionary<int, GameObject> TrackedBodies = new System.Collections.Generic.Dictionary<int, GameObject>();

	private static readonly System.Collections.Generic.List<(string Prefix, IRecordingProvider Provider)> Providers = new System.Collections.Generic.List<(string, IRecordingProvider)>();

	internal static bool Watched => All.Any;

	public static IDisposable Observe(IShownObserver observer)
	{
		IDisposable result = All.Add(observer);
		foreach (var (name, body) in TrackedBodies)
		{
			try
			{
				observer.Tracked(name, body);
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
		return result;
	}

	public static IDisposable Track(string key, GameObject body)
	{
		GameObject body2 = body;
		if (string.IsNullOrEmpty(key) || body2 == null)
		{
			throw new ArgumentException("A tracked object has a key and a body.");
		}
		int name = RecordingNames.Of(key);
		TrackedBodies[name] = body2;
		TellTracked(name, body2);
		return new Subscription(delegate
		{
			if (TrackedBodies.TryGetValue(name, out GameObject value) && !(value.Pointer != body2.Pointer))
			{
				TrackedBodies.Remove(name);
				TellTracked(name, null);
			}
		});
	}

	public static void State(string key, string? value)
	{
		if (!All.Any || string.IsNullOrEmpty(key))
		{
			return;
		}
		int name = RecordingNames.Of(key);
		IShownObserver[] items = All.Items;
		for (int i = 0; i < items.Length; i++)
		{
			try
			{
				items[i].StateChanged(name, value);
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
	}

	public static IDisposable Provide(string prefix, IRecordingProvider provider)
	{
		if (string.IsNullOrEmpty(prefix) || provider == null)
		{
			throw new ArgumentException("A recording provider has a prefix and a provider.");
		}
		(string prefix, IRecordingProvider provider) entry = (prefix: prefix, provider: provider);
		Providers.Add(entry);
		return new Subscription(delegate
		{
			Providers.Remove(entry);
		});
	}

	public static GameObject? Find(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (TrackedBodies.TryGetValue(RecordingNames.Of(key), out GameObject value) && value != null && !value.WasCollected)
		{
			return value;
		}
		foreach (var (value2, recordingProvider) in Providers)
		{
			if (!key.StartsWith(value2, StringComparison.Ordinal))
			{
				continue;
			}
			try
			{
				GameObject gameObject = recordingProvider.Find(key);
				if ((object)gameObject != null && !gameObject.WasCollected)
				{
					return gameObject;
				}
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
		return null;
	}

	public static bool Apply(string key, string? value)
	{
		if (string.IsNullOrEmpty(key))
		{
			return false;
		}
		foreach (var (value2, recordingProvider) in Providers)
		{
			if (!key.StartsWith(value2, StringComparison.Ordinal))
			{
				continue;
			}
			try
			{
				if (recordingProvider.Apply(key, value))
				{
					return true;
				}
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
		return false;
	}

	public static void Placed(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return;
		}
		foreach (var (value, recordingProvider) in Providers)
		{
			if (key.StartsWith(value, StringComparison.Ordinal))
			{
				try
				{
					recordingProvider.Placed(key);
				}
				catch (Exception error)
				{
					Failed(error);
				}
			}
		}
	}

	private static void TellTracked(int name, GameObject? body)
	{
		IShownObserver[] items = All.Items;
		for (int i = 0; i < items.Length; i++)
		{
			try
			{
				items[i].Tracked(name, body);
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
	}

	public static void Note(string modId, string kind, string payload = "", bool mark = false)
	{
		if (string.IsNullOrEmpty(modId) || string.IsNullOrEmpty(kind))
		{
			throw new ArgumentException("A recording note names its mod and its kind.");
		}
		RecordingNote note = new RecordingNote(modId, kind, payload ?? "", mark);
		RecordingNotes.Send(in note, Failed);
	}

	public static IDisposable ObserveNotes(Action<RecordingNote> listener)
	{
		return RecordingNotes.Add(listener);
	}

	internal static void Effect(in ShownEffect effect)
	{
		IShownObserver[] items = All.Items;
		for (int i = 0; i < items.Length; i++)
		{
			try
			{
				items[i].Effect(in effect);
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
	}

	internal static void Sound(in ShownSound sound)
	{
		IShownObserver[] items = All.Items;
		for (int i = 0; i < items.Length; i++)
		{
			try
			{
				items[i].Sound(in sound);
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
	}

	internal static void SoundEnded(long loop)
	{
		IShownObserver[] items = All.Items;
		for (int i = 0; i < items.Length; i++)
		{
			try
			{
				items[i].SoundEnded(loop);
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
	}

	internal static void Model(in ShownModel model)
	{
		IShownObserver[] items = All.Items;
		for (int i = 0; i < items.Length; i++)
		{
			try
			{
				items[i].Model(in model);
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
	}

	internal static void Pose(in ShownPose pose)
	{
		IShownObserver[] items = All.Items;
		for (int i = 0; i < items.Length; i++)
		{
			try
			{
				items[i].Pose(in pose);
			}
			catch (Exception error)
			{
				Failed(error);
			}
		}
	}

	public static ShownAnchor Anchor(Transform? at)
	{
		if (at == null || at.WasCollected)
		{
			return default(ShownAnchor);
		}
		PlayerAgent componentInParent = at.GetComponentInParent<PlayerAgent>();
		if (componentInParent != null)
		{
			return new ShownAnchor(AnchorKind.Player, componentInParent, null, (at.Pointer == componentInParent.transform.Pointer) ? null : at);
		}
		EnemyAgent componentInParent2 = at.GetComponentInParent<EnemyAgent>();
		if (componentInParent2 != null)
		{
			return new ShownAnchor(AnchorKind.Enemy, null, componentInParent2, (at.Pointer == componentInParent2.transform.Pointer) ? null : at);
		}
		Il2CppSystem.Collections.Generic.List<PlayerAgent>.Enumerator enumerator = PlayerManager.PlayerAgentsInLevel.GetEnumerator();
		while (enumerator.MoveNext())
		{
			PlayerAgent current = enumerator.Current;
			Animator animator = ((current == null) ? null : current.AnimatorBody);
			if (animator != null && at.IsChildOf(animator.transform))
			{
				return new ShownAnchor(AnchorKind.Player, current, null, at);
			}
		}
		return default(ShownAnchor);
	}

	private static void Failed(Exception error)
	{
		Plugin.Logger.ErrorOnce("core-recording-observer-failed", "A recording observer failed: " + error);
	}
}
