using Il2CppInterop.Runtime;
using UnityEngine;

namespace ForgeAudio;

internal sealed class NativeVoice
{
	internal readonly GameObject Root;

	internal readonly AudioSource Source;

	internal Playback? Owner;

	internal float WrittenVolume;

	internal float WrittenPitch;

	internal float WrittenPan;

	internal bool Alive
	{
		get
		{
			if (Root != null && !Root.WasCollected && Source != null)
			{
				return !Source.WasCollected;
			}
			return false;
		}
	}

	internal NativeVoice(string name)
	{
		Root = new GameObject(name);
		try
		{
			Object.DontDestroyOnLoad(Root);
			Source = Root.AddComponent(Il2CppType.Of<AudioSource>()).Cast<AudioSource>();
			Source.playOnAwake = false;
			Reset();
		}
		catch
		{
			Object.Destroy(Root);
			throw;
		}
	}

	internal void Reset()
	{
		Owner = null;
		if (Alive)
		{
			Source.Stop();
			Source.clip = null;
			Source.volume = 0f;
			Source.pitch = 1f;
			Source.panStereo = 0f;
			WrittenVolume = 0f;
			WrittenPitch = 1f;
			WrittenPan = 0f;
			Source.spatialBlend = 0f;
			Source.dopplerLevel = 0f;
			Source.loop = false;
		}
	}

	internal string Probe(AudioClip clip)
	{
		Source.clip = clip;
		Source.loop = false;
		Source.pitch = 1f;
		Source.volume = 0f;
		Source.panStereo = 0f;
		Source.time = 0f;
		Source.Play();
		bool isPlaying = Source.isPlaying;
		float time = Source.time;
		Source.Stop();
		Reset();
		return "isPlaying=" + isPlaying + ", time=" + time;
	}
}
