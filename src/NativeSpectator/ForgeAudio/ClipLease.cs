using ForgeCore;
using UnityEngine;

namespace ForgeAudio;

internal sealed class ClipLease
{
	internal readonly string Key;

	internal readonly AudioClip Clip;

	internal readonly long CompressedBytes;

	internal readonly long DecodedBytes;

	internal int References;

	internal ClipLease(string key, AudioClip clip, long compressed, long decoded)
	{
		Key = key;
		Clip = clip;
		CompressedBytes = compressed;
		DecodedBytes = decoded;
		ForgeCore.Assets.Keep(clip);
	}
}
