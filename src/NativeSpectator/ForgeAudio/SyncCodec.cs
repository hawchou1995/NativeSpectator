using System;

namespace ForgeAudio;

internal static class SyncCodec
{
	internal const int MaxVariant = 254;

	internal static SyncedPlay Encode(ulong library, ulong cue, SyncPlace place, float x, float y, float z, float gain, float cueGain, float pitch, float startSeconds, int dimension, int variant)
	{
		SyncedPlay result = default(SyncedPlay);
		result.Library = library;
		result.Cue = cue;
		result.Place = (byte)place;
		result.X = x;
		result.Y = y;
		result.Z = z;
		result.Gain = gain;
		result.CueGain = cueGain;
		result.Pitch = pitch;
		result.StartSeconds = startSeconds;
		result.Dimension = ((place == SyncPlace.TwoD) ? (-1) : dimension);
		result.Variant = (byte)Math.Clamp(variant, 0, 254);
		return result;
	}

	internal static bool TryDecode(in SyncedPlay message, out SyncRequest request, out string reason)
	{
		request = default(SyncRequest);
		reason = "";
		if (message.Place > 1)
		{
			reason = "unknown placement " + message.Place;
			return false;
		}
		SyncPlace place = (SyncPlace)message.Place;
		if (message.Library == 0L || message.Cue == 0L)
		{
			reason = "no library or cue";
			return false;
		}
		if (!In(message.Gain, 0f, 4f) || !In(message.CueGain, 0f, 4f) || !In(message.Pitch, 0.1f, 3f) || !In(message.StartSeconds, 0f, 3600f))
		{
			reason = "gain, cue volume, pitch or start out of range";
			return false;
		}
		if (place == SyncPlace.World && (!float.IsFinite(message.X) || !float.IsFinite(message.Y) || !float.IsFinite(message.Z) || message.Dimension < 0))
		{
			reason = "a world sound needs a finite position and a dimension";
			return false;
		}
		if (message.Variant > 254)
		{
			reason = "variant out of range";
			return false;
		}
		request = new SyncRequest(message.Library, message.Cue, place, message.X, message.Y, message.Z, message.Gain, message.CueGain, message.Pitch, message.StartSeconds, (place == SyncPlace.TwoD) ? (-1) : message.Dimension, message.Variant);
		return true;
	}

	private static bool In(float value, float min, float max)
	{
		if (float.IsFinite(value) && value >= min)
		{
			return value <= max;
		}
		return false;
	}
}
