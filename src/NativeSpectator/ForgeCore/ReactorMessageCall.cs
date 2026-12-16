using LevelGeneration;

namespace ForgeCore;

public sealed class ReactorMessageCall
{
	public LG_WardenObjective_Reactor Reactor { get; internal set; }

	public bool Visible { get; internal set; }

	public string Message { get; set; } = "";

	public string TimerPrefix { get; internal set; } = "";

	public string TimerSuffix { get; internal set; } = "";

	internal ReactorMessageCall Fill(LG_WardenObjective_Reactor reactor, bool visible, string message, string timerPrefix, string timerSuffix)
	{
		Reactor = reactor;
		Visible = visible;
		Message = message;
		TimerPrefix = timerPrefix;
		TimerSuffix = timerSuffix;
		return this;
	}
}
