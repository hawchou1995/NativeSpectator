using System;

namespace ForgeAudio;

internal static class AudioLog
{
	internal static Action<string, AudioFailure> Sink = delegate(string key, AudioFailure error)
	{
		Console.Error.WriteLine("ForgeAudio " + error);
	};

	internal static void Report(string key, AudioFailure error)
	{
		Sink(key, error);
	}

	internal static void Report(string key, AudioError code, string detail)
	{
		Report(key, new AudioFailure(code, detail));
	}

	internal static void Report(AudioFailure error)
	{
		Sink(error.ToString(), error);
	}

	internal static void Report(AudioError code, string detail)
	{
		Report(new AudioFailure(code, detail));
	}
}
