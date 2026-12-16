using System;

namespace ForgeAudio;

public sealed record VolumeControl(string Id, Func<float> Get, Action<float> Set)
{
	public string TextKey => "volume." + Id;
}
