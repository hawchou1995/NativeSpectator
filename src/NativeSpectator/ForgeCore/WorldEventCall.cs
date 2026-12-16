using GameData;

namespace ForgeCore;

public sealed class WorldEventCall
{
	public WardenObjectiveEventData Data { get; }

	public float Duration { get; }

	public bool Result { get; internal set; }

	internal WorldEventCall(WardenObjectiveEventData data, float duration)
	{
		Data = data;
		Duration = duration;
	}
}
